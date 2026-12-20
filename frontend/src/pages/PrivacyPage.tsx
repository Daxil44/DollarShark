import { Link } from 'react-router-dom';
import DollarSharkLogo from '../components/DollarSharkLogo';
import './landing.css';
import './privacy.css';

// Plain-language privacy policy. Keep it true: update it whenever what we store, where, or who processes it changes.
export default function PrivacyPage() {
  return <div className="landing">
    <header className="landing-nav">
      <div className="landing-container nav-inner">
        <Link to="/" aria-label="DollarShark home"><DollarSharkLogo /></Link>
        <div className="footer-links"><Link to="/login">Sign in</Link><Link to="/register">Create account</Link></div>
      </div>
    </header>

    <main className="landing-container privacy">
      <span className="kicker">Privacy</span>
      <h1>Privacy policy</h1>
      <p className="privacy-updated">Last updated: December 5, 2026</p>

      <p>DollarShark is a small personal-finance app run by an individual developer and offered free of charge. This page explains, in plain language, what we store, why, and how you stay in control.</p>

      <h2>What we store</h2>
      <ul>
        <li><strong>Your account:</strong> email address and a securely hashed password (or, if you use <em>Continue with Google</em>, your Google email address and account ID; we never see your Google password).</li>
        <li><strong>Your finance data:</strong> the accounts, categories, rules and transactions you create or import.</li>
        <li><strong>Statement files</strong> you upload (CSV), so imports can be reviewed.</li>
        <li><strong>Basic server logs</strong> (such as IP address and time of requests) to keep the service secure and working, for example to limit repeated sign-in attempts.</li>
      </ul>
      <p>We never ask for your online-banking login, and we don't connect to your bank.</p>

      <h2>What we don't do</h2>
      <ul>
        <li>No ads, no selling or sharing of your data, no tracking or advertising cookies.</li>
        <li>The only cookies are the ones needed to keep you signed in and protect forms.</li>
        <li>Visit counts come from Cloudflare Web Analytics, which uses no cookies and doesn't follow you to other websites.</li>
      </ul>

      <h2>Where your data is kept</h2>
      <p>The app and its database run on Amazon Web Services (AWS) in Ohio, USA. Encrypted backups are stored in AWS in the same region. Data travels over HTTPS.</p>

      <h2>Services we use</h2>
      <ul>
        <li><strong>Amazon Web Services:</strong> hosting, database and backups.</li>
        <li><strong>Google (Gmail):</strong> sends account emails such as email confirmation and password reset.</li>
        <li><strong>Google Sign-In</strong> (optional): only if you choose <em>Continue with Google</em>. We receive your email address and whether Google has verified it.</li>
        <li><strong>Cloudflare Web Analytics:</strong> counts page visits (which page, country, browser and device type) so we know how the site is used. It sets no cookies, doesn't see your finance data, and doesn't build a profile of you.</li>
      </ul>

      <h2>Deleting your data</h2>
      <p>You can delete your account at any time: sign in, click your email at the top, then <em>Delete account</em>. This immediately and permanently removes your account, finance data and uploaded statement files. Copies inside encrypted backups expire automatically within 30 days.</p>

      <h2>Your rights</h2>
      <p>You can view, correct and delete your data in the app at any time. For any other privacy question or request, reply to any email you received from DollarShark.</p>

      <h2>Changes</h2>
      <p>If this policy changes, we'll update the date at the top of this page.</p>

      <p className="privacy-back"><Link to="/">← Back to DollarShark</Link></p>
    </main>

    <footer className="landing-footer">
      <div className="landing-container footer-inner">
        <DollarSharkLogo />
        <span>Personal finance, made clearer.</span>
      </div>
    </footer>
  </div>;
}
