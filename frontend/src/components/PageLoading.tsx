/** Centered spinner while a page (or the session check) loads. Plain Bootstrap CSS, so it doesn't pull in React-Bootstrap. */
export default function PageLoading({ label = 'Loading…' }: { label?: string }) {
  return <div className="auth-loading"><div className="spinner-border" role="status"><span className="visually-hidden">{label}</span></div></div>;
}
