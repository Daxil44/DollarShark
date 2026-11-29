import { useState } from 'react';
import { Dropdown, Form } from 'react-bootstrap';
import InstitutionBadge from './InstitutionBadge';
import { findInstitution, institutions } from '../institutions';

const OTHER = '__other';

/**
 * Bank picker: a list of Canadian banks with badges, plus "Other…" for anything else (credit unions, etc.).
 * The value is always plain text, so accounts saved with a typed-in name still load correctly.
 */
export default function InstitutionPicker({ id, value, onChange }: { id: string; value: string; onChange: (value: string) => void }) {
  const known = findInstitution(value);
  const [other, setOther] = useState(() => value.trim() !== '' && !known);

  function select(key: string | null) {
    if (!key) return;
    if (key === OTHER) {
      setOther(true);
      onChange('');
    } else {
      setOther(false);
      onChange(key);
    }
  }

  return <>
    <Dropdown onSelect={select}>
      <Dropdown.Toggle id={id} variant="light" className="institution-toggle">
        {other
          ? <span className="institution-option"><span className="institution-badge institution-badge-md institution-badge-other" aria-hidden="true">✎</span>Other (type the name below)</span>
          : known
            ? <span className="institution-option"><InstitutionBadge name={value} />{known.name}</span>
            : <span className="text-secondary">Choose your bank…</span>}
      </Dropdown.Toggle>
      <Dropdown.Menu className="institution-menu">
        {institutions.map(institution => <Dropdown.Item key={institution.name} eventKey={institution.name} active={!other && known?.name === institution.name}>
          <span className="institution-option"><InstitutionBadge name={institution.name} size="sm" />{institution.name}</span>
        </Dropdown.Item>)}
        <Dropdown.Divider />
        <Dropdown.Item eventKey={OTHER} active={other}>
          <span className="institution-option"><span className="institution-badge institution-badge-sm institution-badge-other" aria-hidden="true">✎</span>Other (credit union, etc.)…</span>
        </Dropdown.Item>
      </Dropdown.Menu>
    </Dropdown>
    {other && <Form.Control className="mt-2" required maxLength={120} autoFocus value={value}
      onChange={event => onChange(event.target.value)} placeholder="e.g. Coast Capital Savings" aria-label="Institution name" />}
  </>;
}
