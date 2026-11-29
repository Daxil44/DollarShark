using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CsvHelper;
using CsvHelper.Configuration;
using DollarShark.Application.Statements;

namespace DollarShark.Infrastructure.Statements;

/// <summary>
/// Reads bank and credit-card CSV exports into import candidates. Columns are matched by header name, which covers most
/// banks (Scotiabank, Amex, RBC, BMO, ...). Files without a header row (TD, CIBC) are read as
/// date, description, debit, credit[, balance/card number]. Info lines before the header (BMO) are skipped.
/// </summary>
public sealed class StatementCsvParser : IStatementCsvParser
{
    private static readonly string[] TransactionDateHeaders = ["transaction date", "transactiondate", "trans date", "transdate", "date"];
    private static readonly string[] PostedDateHeaders = ["posted date", "posteddate", "posting date", "postingdate", "post date", "postdate", "date processed", "dateprocessed", "date posted"];
    private static readonly string[] DescriptionHeaders = ["description", "transaction description", "transactiondescription", "details", "memo", "merchant", "payee", "narrative", "description 1"];
    private static readonly string[] SubDescriptionHeaders = ["sub-description", "sub description", "subdescription", "description 2"];
    private static readonly string[] SignedAmountHeaders = ["amount", "transaction amount", "transactionamount", "signed amount", "signedamount"];
    private static readonly string[] DebitHeaders = ["debit", "debit amount", "debitamount", "withdrawal", "withdrawals", "money out"];
    private static readonly string[] CreditHeaders = ["credit", "credit amount", "creditamount", "deposit", "deposits", "money in"];
    private static readonly string[] CadAmountHeaders = ["cad$", "cad"];
    private static readonly string[] UsdAmountHeaders = ["usd$", "usd"];
    private static readonly string[] TransactionTypeHeaders = ["transaction type", "debit/credit", "dr/cr", "debit or credit"];
    private static readonly string[] CurrencyHeaders = ["currency", "currency code", "currencycode"];
    private static readonly string[] ReferenceHeaders = ["reference", "reference number", "referencenumber", "reference id", "referenceid", "transaction id", "transactionid", "check number", "checknumber", "ref no", "cheque number"];
    private static readonly string[] DateFormats = [
        "yyyy-MM-dd", "yyyy-M-d", "yyyy/MM/dd", "M/d/yyyy", "MM/dd/yyyy", "M/d/yy", "MM/dd/yy",
        "yyyyMMdd", "d-MMM-yyyy", "dd-MMM-yyyy", "d MMM yyyy", "dd MMM yyyy", "MMM d, yyyy", "MMMM d, yyyy"
    ];
    private static readonly char[] Delimiters = [',', ';', '\t', '|'];
    private const int MaxPreambleLines = 10;
    private static readonly Regex NumericAmount = new(
        @"^[+-]?(?:\d+|\d{1,3}(?:,\d{3})+)(?:\.\d{1,4})?$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public async Task<StatementCsvPreview> ParseAsync(Stream content, int maxRows, CancellationToken cancellationToken, string statementType = "Bank")
    {
        if (maxRows < 1) throw new ArgumentOutOfRangeException(nameof(maxRows));
        var creditCard = statementType == "CreditCard";

        try
        {
            string text;
            using (var reader = new StreamReader(content, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true,
                       bufferSize: 4096, leaveOpen: true))
            {
                text = await reader.ReadToEndAsync(cancellationToken);
            }

            var (body, skippedLines) = SkipPreamble(text);
            var configuration = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = false,
                DetectDelimiter = true,
                DetectDelimiterValues = [",", ";", "\t", "|"],
                IgnoreBlankLines = true,
                TrimOptions = TrimOptions.Trim,
                BadDataFound = _ => throw new StatementCsvFormatException("The CSV contains malformed quoted data."),
                MissingFieldFound = null
            };

            using var csv = new CsvReader(new StringReader(body), configuration);
            if (!await csv.ReadAsync()) throw new StatementCsvFormatException("The CSV file is empty.");
            var firstRow = csv.Parser.Record ?? [];
            if (firstRow.Length == 0 || firstRow.All(string.IsNullOrWhiteSpace))
                throw new StatementCsvFormatException("The CSV header row is empty.");

            var headerless = LooksLikeHeaderlessData(firstRow);
            var layout = headerless ? HeaderlessLayout(firstRow) : ResolveColumns(firstRow);
            var expectedFields = firstRow.Length;
            var candidates = new List<StatementCsvCandidate>();
            var dataRows = 0;

            void AddCurrentRow()
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (++dataRows > maxRows) throw new StatementCsvRowLimitException(maxRows);
                var rowNumber = csv.Parser.Row + skippedLines;
                if (csv.Parser.Count != expectedFields)
                {
                    candidates.Add(InvalidRow(rowNumber, headerless
                        ? $"This row has {csv.Parser.Count} fields; the first row has {expectedFields}."
                        : $"This row has {csv.Parser.Count} fields; the header has {expectedFields}."));
                    return;
                }
                candidates.Add(ParseRow(csv, layout, rowNumber, creditCard));
            }

            if (headerless) AddCurrentRow();
            while (await csv.ReadAsync()) AddCurrentRow();

            return new StatementCsvPreview(candidates, candidates.Count(row => row.Status == "Valid"),
                candidates.Count(row => row.Status == "Invalid"), layout.Format);
        }
        catch (StatementCsvFormatException)
        {
            throw;
        }
        catch (DecoderFallbackException)
        {
            throw new StatementCsvFormatException("The CSV must be valid UTF-8 text.");
        }
        catch (CsvHelperException)
        {
            throw new StatementCsvFormatException("The CSV is malformed. Check its quoting and row structure.");
        }
    }

    /// <summary>Skips leading info lines without any delimiter, such as BMO's "Following data is valid as of …".</summary>
    private static (string Body, int SkippedLines) SkipPreamble(string text)
    {
        var index = 0;
        var skipped = 0;
        while (skipped < MaxPreambleLines && index < text.Length)
        {
            var end = text.IndexOf('\n', index);
            if (end < 0) break;
            if (text.AsSpan(index, end - index).IndexOfAny(Delimiters) >= 0) break;
            index = end + 1;
            skipped++;
        }
        return (text[index..], skipped);
    }

    /// <summary>A first row that is already data: a date, a description, then debit/credit amounts (TD, CIBC).</summary>
    private static bool LooksLikeHeaderlessData(string[] row) =>
        row.Length >= 4 &&
        ParseDate(row[0]) is not null &&
        !string.IsNullOrWhiteSpace(row[1]) &&
        IsAmountOrBlank(row[2]) && IsAmountOrBlank(row[3]) &&
        !(string.IsNullOrWhiteSpace(row[2]) && string.IsNullOrWhiteSpace(row[3]));

    private static bool IsAmountOrBlank(string? value) => string.IsNullOrWhiteSpace(value) || ParseAmount(value) is not null;

    private static Layout HeaderlessLayout(string[] firstRow)
    {
        var isoDate = Regex.IsMatch(firstRow[0].Trim(), @"^\d{4}-\d{1,2}-\d{1,2}$");
        var format = isoDate ? "CIBC layout (no header row)" : "TD layout (no header row)";
        return new Layout(format, TransactionDate: 0, PostedDate: null, Description: 1, SubDescription: null,
            Amount: null, Debit: 2, Credit: 3, CadAmount: null, UsdAmount: null, TransactionType: null, Currency: null, Reference: null);
    }

    private static Layout ResolveColumns(string[] headers)
    {
        var transactionDate = Resolve(headers, TransactionDateHeaders, "transaction date", required: false);
        var postedDate = Resolve(headers, PostedDateHeaders, "posted date", required: false);
        var description = Resolve(headers, DescriptionHeaders, "description");
        var subDescription = Resolve(headers, SubDescriptionHeaders, "sub-description", required: false);
        var amount = Resolve(headers, SignedAmountHeaders, "signed amount", required: false);
        var debit = Resolve(headers, DebitHeaders, "debit", required: false);
        var credit = Resolve(headers, CreditHeaders, "credit", required: false);
        var cadAmount = Resolve(headers, CadAmountHeaders, "CAD$ amount", required: false);
        var usdAmount = Resolve(headers, UsdAmountHeaders, "USD$ amount", required: false);
        var transactionType = Resolve(headers, TransactionTypeHeaders, "transaction type", required: false);
        var currency = Resolve(headers, CurrencyHeaders, "currency", required: false);
        var reference = Resolve(headers, ReferenceHeaders, "reference number", required: false);

        // Some exports only have a posting date (BMO bank accounts): use it as the transaction date.
        if (transactionDate is null)
        {
            transactionDate = postedDate ?? throw new StatementCsvFormatException("A transaction date column could not be identified from the CSV headers.");
            postedDate = null;
        }

        var hasCurrencyAmounts = cadAmount is not null || usdAmount is not null;
        if (amount is not null && (debit is not null || credit is not null))
            throw new StatementCsvFormatException("The CSV contains both signed amount and debit/credit columns. Keep only one amount format so the mapping is unambiguous.");
        if (hasCurrencyAmounts && (amount is not null || debit is not null || credit is not null))
            throw new StatementCsvFormatException("The CSV contains more than one kind of amount column (Amount, Debit/Credit or CAD$/USD$). Keep only one so the mapping is unambiguous.");
        if (amount is null && debit is null && credit is null && !hasCurrencyAmounts)
            throw new StatementCsvFormatException("Required columns are missing. Provide Amount, or both Debit and Credit columns.");
        if (amount is null && !hasCurrencyAmounts && (debit is null || credit is null))
            throw new StatementCsvFormatException("Separate amount format requires both Debit and Credit columns.");

        return new Layout(FormatName(headers), transactionDate.Value, postedDate, description!.Value, subDescription,
            amount, debit, credit, cadAmount, usdAmount, transactionType, currency, reference);
    }

    /// <summary>Friendly name for the import preview, based on tell-tale column names.</summary>
    private static string FormatName(string[] headers)
    {
        var names = headers.Select(NormalizeHeader).ToHashSet(StringComparer.Ordinal);
        if (names.Contains("description1") && (names.Contains("cad") || names.Contains("usd"))) return "RBC";
        if (names.Contains("firstbankcard")) return "BMO bank account";
        if (names.Contains("item") && names.Contains("card") && names.Contains("postingdate")) return "BMO Mastercard";
        if (names.Contains("cardmember")) return "American Express";
        if (names.Contains("subdescription")) return "Scotiabank";
        return "Columns matched by name";
    }

    private static int? Resolve(string[] headers, string[] aliases, string fieldName, bool required = true)
    {
        var normalizedAliases = aliases.Select(NormalizeHeader).ToHashSet(StringComparer.Ordinal);
        var matches = headers.Select((header, index) => (header, index))
            .Where(item => normalizedAliases.Contains(NormalizeHeader(item.header)))
            .Select(item => item.index)
            .ToArray();
        if (matches.Length > 1)
            throw new StatementCsvFormatException($"The CSV has more than one possible {fieldName} column. Rename or remove the duplicate columns.");
        if (matches.Length == 0 && required)
            throw new StatementCsvFormatException($"A {fieldName} column could not be identified from the CSV headers.");
        return matches.Length == 0 ? null : matches[0];
    }

    private static StatementCsvCandidate ParseRow(CsvReader csv, Layout layout, int rowNumber, bool creditCard)
    {
        var errors = new List<string>();
        var rawDate = Field(csv, layout.TransactionDate);
        var transactionDate = ParseDate(rawDate);
        if (transactionDate is null) errors.Add(string.IsNullOrWhiteSpace(rawDate) ? "Transaction date is required." : "Transaction date has an unsupported or invalid format.");

        DateOnly? postedDate = null;
        if (layout.PostedDate is { } postedIndex)
        {
            var rawPostedDate = Field(csv, postedIndex);
            if (!string.IsNullOrWhiteSpace(rawPostedDate))
            {
                postedDate = ParseDate(rawPostedDate);
                if (postedDate is null) errors.Add("Posted date has an unsupported or invalid format.");
            }
        }

        var description = Field(csv, layout.Description)?.Trim() ?? string.Empty;
        if (description.Length == 0) errors.Add("Description is required.");
        var subDescription = layout.SubDescription is { } subDescriptionIndex
            ? NullIfBlank(Field(csv, subDescriptionIndex))
            : null;

        // bankSigns: the amount is known to be negative for money out (debit/credit columns, DEBIT/CREDIT type, RBC).
        // Amounts in a plain signed column are kept exactly as the file has them.
        decimal? amount;
        var bankSigns = false;
        string? columnCurrency = null;
        if (layout.Amount is { } amountIndex)
        {
            var rawAmount = Field(csv, amountIndex);
            amount = ParseAmount(rawAmount);
            if (amount is null) errors.Add(string.IsNullOrWhiteSpace(rawAmount) ? "Amount is required." : "Amount has an unsupported format.");
            if (amount is { } value && layout.TransactionType is { } typeIndex)
            {
                switch (NormalizeHeader(Field(csv, typeIndex)))
                {
                    case "debit" or "dr" or "d":
                        amount = -Math.Abs(value);
                        bankSigns = true;
                        break;
                    case "credit" or "cr" or "c":
                        amount = Math.Abs(value);
                        bankSigns = true;
                        break;
                }
            }
        }
        else if (layout.Debit is { } debitIndex && layout.Credit is { } creditIndex)
        {
            var rawDebit = Field(csv, debitIndex);
            var rawCredit = Field(csv, creditIndex);
            var debit = ParseAmount(rawDebit);
            var credit = ParseAmount(rawCredit);
            if (!string.IsNullOrWhiteSpace(rawDebit) && debit is null) errors.Add("Debit amount has an unsupported format.");
            if (!string.IsNullOrWhiteSpace(rawCredit) && credit is null) errors.Add("Credit amount has an unsupported format.");
            if (string.IsNullOrWhiteSpace(rawDebit) && string.IsNullOrWhiteSpace(rawCredit))
                errors.Add("A debit or credit amount is required.");
            if (debit is not null && credit is not null && debit != 0 && credit != 0)
                errors.Add("A row cannot contain both a non-zero debit and a non-zero credit amount.");
            amount = debit is null && credit is null ? null
                : debit is { } debitValue && debitValue != 0 ? -Math.Abs(debitValue)
                : credit is { } creditValue ? Math.Abs(creditValue)
                : 0m;
            bankSigns = true;
        }
        else
        {
            // RBC: the amount is in CAD$ or USD$, depending on the account's currency.
            var rawCad = layout.CadAmount is { } cadIndex ? Field(csv, cadIndex) : null;
            var rawUsd = layout.UsdAmount is { } usdIndex ? Field(csv, usdIndex) : null;
            var hasCad = !string.IsNullOrWhiteSpace(rawCad);
            var hasUsd = !string.IsNullOrWhiteSpace(rawUsd);
            if (hasCad && hasUsd) errors.Add("A row cannot have both a CAD$ and a USD$ amount.");
            var rawAmount = hasCad ? rawCad : rawUsd;
            columnCurrency = hasCad ? "CAD" : hasUsd ? "USD" : null;
            amount = ParseAmount(rawAmount);
            if (amount is null) errors.Add(string.IsNullOrWhiteSpace(rawAmount) ? "Amount is required." : "Amount has an unsupported format.");
            bankSigns = true;
        }

        // Credit-card statements use "positive = purchase". Flip amounts that use bank signs (negative = money out).
        if (creditCard && bankSigns && amount is { } signed && signed != 0) amount = -signed;

        var currency = (layout.Currency is { } currencyIndex ? NullIfBlank(Field(csv, currencyIndex))?.ToUpperInvariant() : null) ?? columnCurrency;
        if (currency is not null && (currency.Length != 3 || !currency.All(char.IsAsciiLetter)))
            errors.Add("Currency must be a three-letter code, such as CAD or USD.");
        var reference = layout.Reference is { } referenceIndex ? NullIfBlank(Field(csv, referenceIndex)) : null;

        return new StatementCsvCandidate(rowNumber, transactionDate, postedDate, description, amount, currency, reference,
            errors, errors.Count == 0 ? "Valid" : "Invalid", SubDescription: subDescription, SourceAmount: amount);
    }

    private static DateOnly? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return DateOnly.TryParseExact(value.Trim(), DateFormats, CultureInfo.InvariantCulture,
            DateTimeStyles.AllowWhiteSpaces, out var parsed) ? parsed : null;
    }

    private static decimal? ParseAmount(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = value.Trim();
        var parenthesizedNegative = normalized.StartsWith('(') && normalized.EndsWith(')');
        if (parenthesizedNegative) normalized = normalized[1..^1].Trim();
        normalized = new string(normalized.Where(character => char.GetUnicodeCategory(character) != UnicodeCategory.CurrencySymbol && !char.IsWhiteSpace(character)).ToArray());
        if (parenthesizedNegative) normalized = "-" + normalized.TrimStart('+', '-');
        if (!NumericAmount.IsMatch(normalized) ||
            !decimal.TryParse(normalized, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture, out var amount) || amount > 999_999_999_999_999.9999m || amount < -999_999_999_999_999.9999m)
            return null;
        return amount;
    }

    private static string? Field(CsvReader csv, int index) => csv.GetField(index);
    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string NormalizeHeader(string? value) => new((value ?? string.Empty).Where(char.IsAsciiLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    private static StatementCsvCandidate InvalidRow(int rowNumber, string error) =>
        new(rowNumber, null, null, string.Empty, null, null, null, [error], "Invalid");

    private sealed record Layout(
        string Format, int TransactionDate, int? PostedDate, int Description, int? SubDescription, int? Amount, int? Debit, int? Credit,
        int? CadAmount, int? UsdAmount, int? TransactionType, int? Currency, int? Reference);
}
