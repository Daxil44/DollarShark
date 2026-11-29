// Canadian banks and card issuers offered in the Institution picker.
// Badges are our own initials-in-a-colour design (no bank logos: those are trademarks).
// The account still stores plain text, so "Other" names and older accounts keep working.

export type Institution = {
  name: string;          // what gets saved on the account
  short: string;         // 1–4 characters shown in the badge
  color: string;         // badge background
  aliases?: string[];    // other spellings people type, matched case-insensitively
};

export const institutions: Institution[] = [
  { name: 'RBC Royal Bank', short: 'RBC', color: '#0B5CAB', aliases: ['rbc', 'royal bank', 'royal bank of canada'] },
  { name: 'TD', short: 'TD', color: '#2E7D32', aliases: ['td canada trust', 'td bank', 'toronto-dominion'] },
  { name: 'Scotiabank', short: 'S', color: '#D7262E', aliases: ['scotia', 'bank of nova scotia', 'bns'] },
  { name: 'BMO', short: 'BMO', color: '#0079C1', aliases: ['bank of montreal', 'bmo bank of montreal'] },
  { name: 'CIBC', short: 'CIBC', color: '#A6192E', aliases: ['canadian imperial bank of commerce'] },
  { name: 'National Bank', short: 'NB', color: '#C8102E', aliases: ['national bank of canada', 'banque nationale', 'nbc'] },
  { name: 'Desjardins', short: 'D', color: '#00874E', aliases: ['caisse desjardins'] },
  { name: 'Tangerine', short: 'T', color: '#EA7600' },
  { name: 'Simplii Financial', short: 'Si', color: '#B0127A', aliases: ['simplii'] },
  { name: 'EQ Bank', short: 'EQ', color: '#5B2A86', aliases: ['eq', 'equitable bank'] },
  { name: 'ATB Financial', short: 'ATB', color: '#0067B1', aliases: ['atb'] },
  { name: 'American Express', short: 'AX', color: '#1F6FC5', aliases: ['amex'] },
  { name: 'Capital One', short: 'C1', color: '#0E4A70', aliases: ['capitalone'] },
  { name: 'PC Financial', short: 'PC', color: '#3A3A3A', aliases: ['president\'s choice', 'presidents choice', 'pc mastercard'] },
  { name: 'Rogers Bank', short: 'R', color: '#C4161C', aliases: ['rogers'] },
  { name: 'Wealthsimple', short: 'W', color: '#1C1C1C' },
  { name: 'Questrade', short: 'Q', color: '#2F7D32' },
  { name: 'Neo Financial', short: 'N', color: '#26323D', aliases: ['neo'] },
  { name: 'KOHO', short: 'K', color: '#4B3BBF', aliases: ['koho'] },
];

const normalize = (value: string) => value.trim().toLowerCase().replace(/\s+/g, ' ');

/** The known institution matching a saved name (exact name or alias), if any. */
export function findInstitution(name: string): Institution | undefined {
  const key = normalize(name);
  if (!key) return undefined;
  return institutions.find(i => normalize(i.name) === key || i.aliases?.some(alias => normalize(alias) === key));
}

/** Badge text for any name: the known short form, otherwise up to two initials ("Coast Capital" → "CC"). */
export function initialsFor(name: string): string {
  const known = findInstitution(name);
  if (known) return known.short;
  const words = name.trim().split(/\s+/).filter(Boolean);
  if (words.length === 0) return '?';
  return (words.length === 1 ? words[0].slice(0, 2) : words[0][0] + words[1][0]).toUpperCase();
}
