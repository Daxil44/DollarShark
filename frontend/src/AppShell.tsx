import { Suspense, useState } from 'react';
import { Alert, Button, Container, Nav, Navbar } from 'react-bootstrap';
import { Link, Navigate, NavLink, Route, Routes, useLocation, useNavigate } from 'react-router-dom';
import { apiErrorMessage } from './api';
import { useAuth } from './auth';
import { lazyPage } from './lazyPage';
import DollarSharkLogo from './components/DollarSharkLogo';
import ErrorBoundary from './components/ErrorBoundary';
import PageLoading from './components/PageLoading';

// The signed-in part of the app (navbar + finance pages). Loaded only after sign-in, so the landing and
// sign-in pages never download it. Each page inside is its own file too (the Dashboard's charts load only there).
const DashboardPage = lazyPage(() => import('./pages/DashboardPage'));
const AccountsPage = lazyPage(() => import('./pages/AccountsPage'));
const CategoriesPage = lazyPage(() => import('./pages/CategoriesPage'));
const TransactionsPage = lazyPage(() => import('./pages/TransactionsPage'));
const StatementsPage = lazyPage(() => import('./pages/StatementsPage'));
const AccountPage = lazyPage(() => import('./pages/AccountPage'));

export default function AppShell() {
  const { user, checking, logout } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const [error, setError] = useState('');
  const [signingOut, setSigningOut] = useState(false);

  if (checking) return <PageLoading label="Checking session…" />;
  if (!user) return signingOut
    ? <Navigate to="/" replace />
    : <Navigate to="/login" replace state={{ from: { pathname: location.pathname, search: location.search, hash: location.hash } }} />;

  async function signOut() {
    setError('');
    setSigningOut(true);
    try {
      await logout();
      navigate('/', { replace: true });
    } catch (logoutError) {
      setError(apiErrorMessage(logoutError));
    } finally {
      setSigningOut(false);
    }
  }

  return <div className="app-shell">
    <Navbar expand="lg" className="topbar"><Container>
      <Navbar.Brand as={Link} to="/dashboard" className="brand" aria-label="DollarShark home"><DollarSharkLogo /></Navbar.Brand>
      <Navbar.Toggle aria-controls="main-nav" />
      <Navbar.Collapse id="main-nav"><Nav className="me-auto">
        <Nav.Link as={NavLink} to="/dashboard">Dashboard</Nav.Link>
        <Nav.Link as={NavLink} to="/accounts">Accounts</Nav.Link>
        <Nav.Link as={NavLink} to="/categories">Categories</Nav.Link>
        <Nav.Link as={NavLink} to="/transactions">Transactions</Nav.Link>
        <Nav.Link as={NavLink} to="/statements">Statements</Nav.Link>
      </Nav><div className="user-controls"><Link to="/account" className="local-label account-link" title="Account settings"><span className="status-dot" />{user.email}</Link><Button size="sm" variant="outline-secondary" onClick={() => void signOut()} disabled={signingOut}>{signingOut ? 'Signing out…' : 'Sign out'}</Button></div></Navbar.Collapse>
    </Container></Navbar>
    <main><Container className="main-content">
      {error && <Alert variant="danger" dismissible onClose={() => setError('')}>{error}</Alert>}
      <ErrorBoundary key={location.pathname}><Suspense fallback={<PageLoading />}><Routes>
        <Route path="/dashboard" element={<DashboardPage />} />
        <Route path="/accounts" element={<AccountsPage />} />
        <Route path="/categories" element={<CategoriesPage />} />
        <Route path="/transactions" element={<TransactionsPage />} />
        <Route path="/statements" element={<StatementsPage />} />
        <Route path="/account" element={<AccountPage />} />
        <Route path="*" element={<Navigate to="/dashboard" replace />} />
      </Routes></Suspense></ErrorBoundary>
      <footer>DollarShark <span>·</span> Personal finance, made clearer. <span>·</span> <Link to="/privacy">Privacy</Link></footer>
    </Container></main>
  </div>;
}
