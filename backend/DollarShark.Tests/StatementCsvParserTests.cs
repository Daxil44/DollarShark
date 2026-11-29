using System.Text;
using DollarShark.Application.Statements;
using DollarShark.Infrastructure.Statements;

namespace DollarShark.Tests;

public sealed class StatementCsvParserTests
{
    private readonly StatementCsvParser parser = new();

    [Fact]
    public async Task ParsesUtf8BomQuotedSignedAmountsAndOptionalFields()
    {
        const string csv = "Transaction Date,Posted Date,Description,Amount,Currency,Reference Number\r\n" +
            "2026-01-05,2026-01-06,\"Coffee, \"\"The Good\"\" Shop\",-$12.34,CAD,REF-7\r\n";
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();

        var preview = await Parse(bytes);

        var candidate = Assert.Single(preview.Candidates);
        Assert.Equal(2, candidate.SourceRowNumber);
        Assert.Equal(new DateOnly(2026, 1, 5), candidate.TransactionDate);
        Assert.Equal(new DateOnly(2026, 1, 6), candidate.PostedDate);
        Assert.Equal("Coffee, \"The Good\" Shop", candidate.Description);
        Assert.Equal(-12.34m, candidate.Amount);
        Assert.Equal("CAD", candidate.Currency);
        Assert.Equal("REF-7", candidate.ReferenceNumber);
        Assert.Equal("Valid", candidate.Status);
        Assert.Equal(1, preview.ValidRows);
    }

    [Fact]
    public async Task ParsesScotiabankSubDescriptionAndTreatsEmptyValuesAsNull()
    {
        const string csv = "Transaction Date,Description,Sub-description,Amount\n" +
            "2026-01-05,Interac e-Transfer,Jane Sample,-25.00\n" +
            "2026-01-06,Coffee,, -4.50\n";

        var preview = await Parse(Encoding.UTF8.GetBytes(csv));

        Assert.Equal(2, preview.ValidRows);
        Assert.Equal("Jane Sample", preview.Candidates[0].SubDescription);
        Assert.Null(preview.Candidates[1].SubDescription);
    }

    [Fact]
    public async Task ParsesAmexStyleCsvAndPreservesExistingCandidateFieldsWithoutSubDescription()
    {
        const string csv = "Date,Description,Card Member,Account #,Amount\n" +
            "9/20/2026,UBER EATS,SAMPLE MEMBER,0000,22.07\n";

        var candidate = Assert.Single((await Parse(Encoding.UTF8.GetBytes(csv))).Candidates);

        Assert.Equal(new DateOnly(2026, 9, 20), candidate.TransactionDate);
        Assert.Equal("UBER EATS", candidate.Description);
        Assert.Equal(22.07m, candidate.Amount);
        Assert.Equal(22.07m, candidate.SourceAmount);
        Assert.Null(candidate.SubDescription);
    }

    [Fact]
    public async Task MapsSeparateDebitAndCreditColumnsToExpenseAndIncomeSigns()
    {
        const string csv = "Date,Description,Debit,Credit\n2026-01-05,Groceries,25.70,\n2026-01-06,Paycheck,,1200.00\n";

        var preview = await Parse(Encoding.UTF8.GetBytes(csv));

        Assert.Equal(-25.70m, preview.Candidates[0].Amount);
        Assert.Equal(1200.00m, preview.Candidates[1].Amount);
        Assert.Equal(2, preview.ValidRows);
    }

    [Fact]
    public async Task DetectsSemicolonDelimitedCsvFiles()
    {
        const string csv = "Date;Description;Amount\r\n2026-01-05;Coffee;-4.25\r\n";

        var preview = await Parse(Encoding.UTF8.GetBytes(csv));

        var candidate = Assert.Single(preview.Candidates);
        Assert.Equal("Valid", candidate.Status);
        Assert.Equal(new DateOnly(2026, 1, 5), candidate.TransactionDate);
        Assert.Equal(-4.25m, candidate.Amount);
    }

    [Fact]
    public async Task InvalidDatesAmountsAndCurrenciesReturnInvalidRowDiagnostics()
    {
        const string csv = "Date,Description,Amount,Currency\nnot-a-date,Coffee,twelve,US\n2026-01-05,Refund,5.00,USD\n";

        var preview = await Parse(Encoding.UTF8.GetBytes(csv));

        Assert.Equal(2, preview.Candidates.Count);
        Assert.Equal("Invalid", preview.Candidates[0].Status);
        Assert.Equal(3, preview.Candidates[0].ValidationMessages.Count);
        Assert.Equal("Valid", preview.Candidates[1].Status);
        Assert.Equal(1, preview.InvalidRows);
    }

    [Fact]
    public async Task EmptyOptionalsAreAcceptedAndMalformedFieldCountIsAnInvalidCandidate()
    {
        const string csv = "Date,Description,Amount,Posted Date,Currency,Reference Number\n" +
            "2026-01-05,Coffee,-4.20,,,\n" +
            "2026-01-06,Malformed,Extra,4.20\n";

        var preview = await Parse(Encoding.UTF8.GetBytes(csv));

        Assert.Equal(2, preview.Candidates.Count);
        Assert.Equal("Valid", preview.Candidates[0].Status);
        Assert.Null(preview.Candidates[0].PostedDate);
        Assert.Null(preview.Candidates[0].Currency);
        Assert.Equal("Invalid", preview.Candidates[1].Status);
        Assert.Contains("fields", Assert.Single(preview.Candidates[1].ValidationMessages));
    }

    [Fact]
    public async Task EmptyCsvMissingColumnsAndAmbiguousColumnsHaveClearErrors()
    {
        var empty = await Assert.ThrowsAsync<StatementCsvFormatException>(() => Parse(Encoding.UTF8.GetBytes("")));
        Assert.Contains("empty", empty.Message, StringComparison.OrdinalIgnoreCase);

        var missing = await Assert.ThrowsAsync<StatementCsvFormatException>(() => Parse(Encoding.UTF8.GetBytes("Date,Description\n")));
        Assert.Contains("amount", missing.Message, StringComparison.OrdinalIgnoreCase);

        var ambiguous = await Assert.ThrowsAsync<StatementCsvFormatException>(() =>
            Parse(Encoding.UTF8.GetBytes("Date,Transaction Date,Description,Amount\n")));
        Assert.Contains("more than one", ambiguous.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RejectsMalformedQuotedCsvAndRowLimitOverflow()
    {
        var malformed = await Parse(Encoding.UTF8.GetBytes("Date,Description,Amount\n2026-01-01,\"unfinished,2.00\n"));
        Assert.Equal("Invalid", Assert.Single(malformed.Candidates).Status);
        Assert.Contains("fields", Assert.Single(malformed.Candidates[0].ValidationMessages), StringComparison.OrdinalIgnoreCase);

        const string csv = "Date,Description,Amount\n2026-01-01,A,1.00\n2026-01-02,B,2.00\n";
        await Assert.ThrowsAsync<StatementCsvRowLimitException>(() => Parse(Encoding.UTF8.GetBytes(csv), maxRows: 1));
    }

    // ---- Canadian bank layouts (sample rows in each bank's export shape; amounts and merchants are made up) ----

    [Fact]
    public async Task ReadsTdExportWithoutHeaderRow()
    {
        // TD: no header; date, description, withdrawal, deposit, balance.
        const string csv = "11/03/2026,TIM HORTONS #4410,4.75,,1520.30\r\n" +
            "11/04/2026,PAYROLL DEP ACME CORP,,2450.00,3970.30\r\n" +
            "11/05/2026,\"LOBLAWS #1012, TORONTO\",85.20,,3885.10\r\n";

        var preview = await Parse(Encoding.UTF8.GetBytes(csv));

        Assert.Equal("TD layout (no header row)", preview.DetectedFormat);
        Assert.Equal(3, preview.ValidRows);
        Assert.Equal(1, preview.Candidates[0].SourceRowNumber);
        Assert.Equal(new DateOnly(2026, 11, 3), preview.Candidates[0].TransactionDate);
        Assert.Equal("TIM HORTONS #4410", preview.Candidates[0].Description);
        Assert.Equal(-4.75m, preview.Candidates[0].Amount);
        Assert.Equal(2450.00m, preview.Candidates[1].Amount);
        Assert.Equal("LOBLAWS #1012, TORONTO", preview.Candidates[2].Description);
    }

    [Fact]
    public async Task TdCreditCardPurchasesArePositiveAndPaymentsNegative()
    {
        const string csv = "11/03/2026,AMAZON.CA,42.10,,642.10\n11/10/2026,PAYMENT - THANK YOU,,600.00,42.10\n";

        var preview = await Parse(Encoding.UTF8.GetBytes(csv), statementType: "CreditCard");

        Assert.Equal(42.10m, preview.Candidates[0].Amount);
        Assert.Equal(-600.00m, preview.Candidates[1].Amount);
    }

    [Fact]
    public async Task ReadsCibcBankAndCardExportsWithoutHeaderRow()
    {
        // CIBC bank: date (ISO), description, debit, credit.
        var bank = await Parse(Encoding.UTF8.GetBytes(
            "2026-11-03,Point of Sale - Interac RETAIL PURCHASE METRO,63.18,\n2026-11-05,Payroll Deposit ACME,,1800.00\n"));
        Assert.Equal("CIBC layout (no header row)", bank.DetectedFormat);
        Assert.Equal(-63.18m, bank.Candidates[0].Amount);
        Assert.Equal(1800.00m, bank.Candidates[1].Amount);

        // CIBC credit card: same plus a masked card number column.
        var card = await Parse(Encoding.UTF8.GetBytes(
            "2026-11-02,UBER CANADA/UBEREATS TORONTO ON,31.45,,4500********1234\n2026-11-15,PAYMENT THANK YOU/PAIEMENT MERCI,,250.00,4500********1234\n"),
            statementType: "CreditCard");
        Assert.Equal(2, card.ValidRows);
        Assert.Equal(31.45m, card.Candidates[0].Amount);
        Assert.Equal(-250.00m, card.Candidates[1].Amount);
    }

    [Fact]
    public async Task ReadsRbcExportWithCadAndUsdColumns()
    {
        const string csv = "\"Account Type\",\"Account Number\",\"Transaction Date\",\"Cheque Number\",\"Description 1\",\"Description 2\",\"CAD$\",\"USD$\"\n" +
            "Chequing,06702-5012345,11/3/2026,,\"Interac purchase\",\"SHOPPERS DRUG MART\",-24.99,\n" +
            "Chequing,06702-5012345,11/4/2026,123,\"Cheque\",\"\",-500.00,\n" +
            "Chequing,06702-5012345,11/5/2026,,\"Payroll deposit\",\"ACME CORP\",2450.00,\n" +
            "US Savings,06702-5099999,11/6/2026,,\"Deposit\",\"\",,100.00\n";

        var preview = await Parse(Encoding.UTF8.GetBytes(csv));

        Assert.Equal("RBC", preview.DetectedFormat);
        Assert.Equal(4, preview.ValidRows);
        Assert.Equal("Interac purchase", preview.Candidates[0].Description);
        Assert.Equal("SHOPPERS DRUG MART", preview.Candidates[0].SubDescription);
        Assert.Equal(-24.99m, preview.Candidates[0].Amount);
        Assert.Equal("CAD", preview.Candidates[0].Currency);
        Assert.Equal("123", preview.Candidates[1].ReferenceNumber);
        Assert.Equal(2450.00m, preview.Candidates[2].Amount);
        Assert.Equal(100.00m, preview.Candidates[3].Amount);
        Assert.Equal("USD", preview.Candidates[3].Currency);
    }

    [Fact]
    public async Task RbcVisaPurchasesBecomePositiveOnCreditCardStatements()
    {
        const string csv = "Account Type,Account Number,Transaction Date,Cheque Number,Description 1,Description 2,CAD$,USD$\n" +
            "Visa,4510********1234,11/3/2026,,AMAZON.CA,,-45.67,\n" +
            "Visa,4510********1234,11/20/2026,,PAYMENT - THANK YOU / PAIEMENT - MERCI,,500.00,\n";

        var preview = await Parse(Encoding.UTF8.GetBytes(csv), statementType: "CreditCard");

        Assert.Equal(45.67m, preview.Candidates[0].Amount);
        Assert.Equal(-500.00m, preview.Candidates[1].Amount);
    }

    [Fact]
    public async Task ReadsBmoBankExportAfterSkippingInfoLines()
    {
        const string csv = "Following data is valid as of 20261120103045 (Year/Month/Day/Hour/Minute/Second)\n" +
            "\n" +
            "First Bank Card,Transaction Type,Date Posted, Transaction Amount,Description\n" +
            "'5191230000001234',DEBIT,20261103,-45.67,[DN]METRO #123 TORONTO\n" +
            "'5191230000001234',CREDIT,20261105,2450.00,[DD]PAYROLL ACME CORP\n" +
            "'5191230000001234',DEBIT,20261107,12.00,[SC]MONTHLY PLAN FEE\n";

        var preview = await Parse(Encoding.UTF8.GetBytes(csv));

        Assert.Equal("BMO bank account", preview.DetectedFormat);
        Assert.Equal(3, preview.ValidRows);
        Assert.Equal(4, preview.Candidates[0].SourceRowNumber);   // real line number in the file
        Assert.Equal(new DateOnly(2026, 11, 3), preview.Candidates[0].TransactionDate);
        Assert.Null(preview.Candidates[0].PostedDate);
        Assert.Equal(-45.67m, preview.Candidates[0].Amount);
        Assert.Equal(2450.00m, preview.Candidates[1].Amount);
        Assert.Equal(-12.00m, preview.Candidates[2].Amount);     // DEBIT always means money out
    }

    [Fact]
    public async Task ReadsBmoMastercardExportWithPurchasesPositive()
    {
        const string csv = "Item #,Card #,Transaction Date,Posting Date,Transaction Amount,Description\n" +
            "1,'5191230000005678',20261102,20261104,23.45,AMAZON.CA AMAZON.CA ON\n" +
            "2,'5191230000005678',20261110,20261110,-200.00,PAYMENT RECEIVED - THANK YOU\n";

        var preview = await Parse(Encoding.UTF8.GetBytes(csv), statementType: "CreditCard");

        Assert.Equal("BMO Mastercard", preview.DetectedFormat);
        Assert.Equal(new DateOnly(2026, 11, 2), preview.Candidates[0].TransactionDate);
        Assert.Equal(new DateOnly(2026, 11, 4), preview.Candidates[0].PostedDate);
        Assert.Equal(23.45m, preview.Candidates[0].Amount);
        Assert.Equal(-200.00m, preview.Candidates[1].Amount);
    }

    [Fact]
    public async Task ExistingFormatsKeepTheirAmountsAndGetAFormatName()
    {
        var amex = await Parse(Encoding.UTF8.GetBytes("Date,Description,Card Member,Account #,Amount\n9/20/2026,UBER EATS,SAMPLE MEMBER,0000,22.07\n"), statementType: "CreditCard");
        Assert.Equal("American Express", amex.DetectedFormat);
        Assert.Equal(22.07m, amex.Candidates[0].Amount);   // signed column: kept exactly as in the file

        var scotia = await Parse(Encoding.UTF8.GetBytes("Transaction Date,Description,Sub-description,Amount\n2026-01-05,Coffee,,-4.50\n"));
        Assert.Equal("Scotiabank", scotia.DetectedFormat);
        Assert.Equal(-4.50m, scotia.Candidates[0].Amount);

        var generic = await Parse(Encoding.UTF8.GetBytes("Date,Description,Debit,Credit\n2026-01-05,Groceries,25.70,\n"), statementType: "CreditCard");
        Assert.Equal("Columns matched by name", generic.DetectedFormat);
        Assert.Equal(25.70m, generic.Candidates[0].Amount);  // a debit on a card is a purchase
    }

    [Fact]
    public async Task HeaderRowStartingWithAWordIsNotMistakenForData()
    {
        var preview = await Parse(Encoding.UTF8.GetBytes("Date,Description,Withdrawals,Deposits,Balance\n11/03/2026,COFFEE,4.75,,100.00\n"));

        Assert.Equal("Columns matched by name", preview.DetectedFormat);
        Assert.Equal(2, preview.Candidates[0].SourceRowNumber);
        Assert.Equal(-4.75m, preview.Candidates[0].Amount);
    }

    private Task<StatementCsvPreview> Parse(byte[] bytes, int maxRows = 100, string statementType = "Bank") =>
        parser.ParseAsync(new MemoryStream(bytes), maxRows, CancellationToken.None, statementType);
}
