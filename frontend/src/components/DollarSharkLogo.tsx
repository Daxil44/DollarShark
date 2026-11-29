/** DollarShark logo: a shark fin rising from the water inside a coin. Same artwork as public/favicon.svg. */
export function DollarSharkMark({ className = 'dollarshark-mark' }: { className?: string }) {
  return <svg className={className} viewBox="0 0 48 48" aria-hidden="true" focusable="false">
    <circle cx="24" cy="24" r="24" fill="#123c46" />
    <circle cx="24" cy="24" r="18.5" fill="none" stroke="#48c78e" strokeWidth="2.4" />
    <path d="M14.5 29C18 24 22 16.5 29 12.5c-1.6 6-1 11.6 3 16.5Z" fill="#ffffff" />
    <path d="M11 31.6c2.2-1.8 4.4-1.8 6.6 0s4.4 1.8 6.6 0 4.4-1.8 6.6 0 4.4 1.8 6.6 0" fill="none" stroke="#48c78e" strokeWidth="2.4" strokeLinecap="round" />
  </svg>;
}

export default function DollarSharkLogo() {
  return <span className="dollarshark-brand" aria-label="DollarShark">
    <DollarSharkMark />
    <span className="dollarshark-wordmark">Dollar<span>Shark</span></span>
  </span>;
}
