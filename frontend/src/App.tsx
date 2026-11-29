import { Suspense } from 'react';
import { Navigate, Route, Routes } from 'react-router-dom';
import { useAuth } from './auth';
import { lazyPage } from './lazyPage';
import PageLoading from './components/PageLoading';
import './App.css';

// Every page is its own file, downloaded the first time it's opened. The landing and sign-in pages stay small:
// they never load the signed-in shell, the Bootstrap components it uses, or the Dashboard's charts.
const AppShell = lazyPage(() => import('./AppShell'));
const AuthPage = lazyPage(() => import('./pages/AuthPage'));
const LandingPage = lazyPage(() => import('./pages/LandingPage'));
const PrivacyPage = lazyPage(() => import('./pages/PrivacyPage'));
const ConfirmEmailPage = lazyPage(() => import('./pages/AccountEmailPages').then(m => ({ default: m.ConfirmEmailPage })));
const ForgotPasswordPage = lazyPage(() => import('./pages/AccountEmailPages').then(m => ({ default: m.ForgotPasswordPage })));
const ResetPasswordPage = lazyPage(() => import('./pages/AccountEmailPages').then(m => ({ default: m.ResetPasswordPage })));

function HomeRoute() {
  const { user, checking } = useAuth();
  if (checking) return <PageLoading label="Checking session…" />;
  if (user) return <Navigate to="/dashboard" replace />;
  return <LandingPage />;
}

export default function App() {
  return <Suspense fallback={<PageLoading />}><Routes>
    <Route path="/" element={<HomeRoute />} />
    <Route path="/login" element={<AuthPage mode="login" />} />
    <Route path="/register" element={<AuthPage mode="register" />} />
    <Route path="/forgot-password" element={<ForgotPasswordPage />} />
    <Route path="/reset-password" element={<ResetPasswordPage />} />
    <Route path="/confirm-email" element={<ConfirmEmailPage />} />
    <Route path="/privacy" element={<PrivacyPage />} />
    <Route path="*" element={<AppShell />} />
  </Routes></Suspense>;
}
