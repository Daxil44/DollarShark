import { findInstitution, initialsFor } from '../institutions';

/** Small coloured initials square for a bank. Unknown names get neutral grey initials. */
export default function InstitutionBadge({ name, size = 'md' }: { name: string; size?: 'sm' | 'md' }) {
  const known = findInstitution(name);
  const text = initialsFor(name);
  return <span
    className={`institution-badge institution-badge-${size}${text.length >= 3 ? ' is-long' : ''}`}
    style={{ background: known?.color ?? '#7b8a87' }}
    aria-hidden="true"
  >{text}</span>;
}
