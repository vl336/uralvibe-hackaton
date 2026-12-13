import type { ReactNode } from 'react';
import { Link, Navigate, Route, Routes, useLocation, useParams, useSearchParams } from 'react-router';
import { canRunAnalytics, getUserRoleLabel } from '@/entities/user';
import { AppSectionLayout } from '@/widgets/app-section-layout';
import { useAuth } from '@/features/auth';
import { ResultExport } from '@/features/export-result';
import { AccessPage } from '@/pages/access';
import { ConfirmEmailPage } from '@/pages/confirm-email';
import { DialogsPage } from '@/pages/dialogs';
import { ForgotPasswordPage } from '@/pages/forgot-password';
import { HomePage } from '@/pages/home';
import { LoginPage } from '@/pages/login';
import { ProfilePage } from '@/pages/profile';
import { RegistrationPage } from '@/pages/registration';
import { ReportsPage } from '@/pages/reports';
import { ResetPasswordPage } from '@/pages/reset-password';
import { UsagePage } from '@/pages/usage';
import { WorkspacePage } from '@/pages/workspace';

function DashboardRedirect() {
  const { id } = useParams();
  const [params] = useSearchParams();
  const next = new URLSearchParams();
  if (params.get('theme') === 'white') next.set('theme', 'white');
  if (id === 'new') {
    const chat = params.get('conversationId');
    if (chat) next.set('conversationId', chat);
  } else if (id) {
    const token = params.get('shareToken');
    if (token) next.set('shareToken', token);
  }
  if (id) next.set('dashboardId', id);
  return <Navigate to={{ pathname: '/workspace', search: next.toString() }} replace />;
}

function SessionLoading() {
  return (
    <main aria-busy="true" aria-label="Проверка сессии" style={{ minBlockSize: '100svh', background: 'var(--surface-page)' }} />
  );
}

const guestOnlyPaths = new Set([
  '/login',
  '/registration',
  '/forgot-password',
  '/reset-password',
  '/confirm-email',
]);

function getSafeReturnUrl(params: URLSearchParams, fallback: string): string {
  const raw = params.get('returnUrl');
  if (!raw || !raw.startsWith('/') || raw.startsWith('//') || raw.startsWith('/\\')) {
    return fallback;
  }

  try {
    const parsed = new URL(raw, window.location.origin);
    if (parsed.origin !== window.location.origin || guestOnlyPaths.has(parsed.pathname)) {
      return fallback;
    }
    return `${parsed.pathname}${parsed.search}${parsed.hash}`;
  } catch {
    return fallback;
  }
}

function ProtectedRoute({
  loginHref,
  children,
  adminOnly = false,
}: {
  loginHref: string;
  children: ReactNode;
  adminOnly?: boolean;
}) {
  const { status, user } = useAuth();
  const { pathname, search, hash } = useLocation();
  if (status === 'loading') {
    return <SessionLoading />;
  }
  if (status === 'signed-out') return <Navigate to={loginHref} replace />;
  if (status === 'unauthenticated') {
    const target = `${pathname}${search}${hash}`;
    if (pathname === '/' && !search && !hash) {
      return <Navigate to={loginHref} replace />;
    }
    const separator = loginHref.includes('?') ? '&' : '?';
    return <Navigate to={`${loginHref}${separator}returnUrl=${encodeURIComponent(target)}`} replace />;
  }
  if (user && ['/', '/reports', '/dialogs', '/workspace'].includes(pathname) && !canRunAnalytics(user)) {
    const section = pathname === '/reports' ? 'reports' : pathname === '/dialogs' ? 'dialogs' : 'home';
    const white = new URLSearchParams(search).get('theme') === 'white';
    return <AppSectionLayout section={section} breadcrumb="Аналитика" white={white} role={getUserRoleLabel(user.role)}>
      <section role="status">
        <h1>Аналитика недоступна</h1>
        <p>Попросите администратора проверить разрешение на аналитику и назначенные подразделения.</p>
        <Link to={white ? '/settings?theme=white' : '/settings'}>Мои права доступа</Link>
      </section>
    </AppSectionLayout>;
  }
  if (adminOnly && user?.role !== 'ADMIN') {
    return <Navigate to={{ pathname: '/settings', search }} replace />;
  }
  return <>{children}</>;
}

function GuestOnlyRoute({
  homeHref,
  children,
}: {
  homeHref: string;
  children: ReactNode;
}) {
  const { status } = useAuth();
  if (status === 'loading') {
    return <SessionLoading />;
  }
  if (status === 'authenticated') {
    return <Navigate to={homeHref} replace />;
  }
  return <>{children}</>;
}

export function AppRouter() {
  const { hash } = useLocation();
  const [params] = useSearchParams();
  const theme = params.get('theme') === 'white' ? 'white' : 'paper';
  const themeSearch = params.get('theme') === theme ? `?theme=${theme}` : '';
  const homeHref = `/${themeSearch}`;
  const returnHref = getSafeReturnUrl(params, homeHref);
  const loginHref = `/login${themeSearch}`;
  const registrationHref = `/registration${themeSearch}`;
  const forgotPasswordHref = `/forgot-password${themeSearch}`;

  return (
    <div data-theme={theme}>
      <Routes>
        <Route
          index
          element={
            <ProtectedRoute loginHref={loginHref}>
              <HomePage />
            </ProtectedRoute>
          }
        />
        <Route
          path="/login"
          element={
            <GuestOnlyRoute homeHref={returnHref}>
              <LoginPage
                registrationHref={registrationHref}
                forgotPasswordHref={forgotPasswordHref}
                successHref={returnHref}
              />
            </GuestOnlyRoute>
          }
        />
        <Route
          path="/registration"
          element={
            <GuestOnlyRoute homeHref={homeHref}>
              <RegistrationPage loginHref={loginHref} successHref={homeHref} />
            </GuestOnlyRoute>
          }
        />
        <Route
          path="/forgot-password"
          element={
            <GuestOnlyRoute homeHref={homeHref}>
              <ForgotPasswordPage loginHref={loginHref} />
            </GuestOnlyRoute>
          }
        />
        <Route
          path="/reset-password"
          element={
            <ResetPasswordPage loginHref={loginHref} forgotPasswordHref={forgotPasswordHref} />
          }
        />
        <Route
          path="/confirm-email"
          element={<ConfirmEmailPage loginHref={loginHref} />}
        />
        <Route
          path="/workspace"
          element={
            <ProtectedRoute loginHref={loginHref}>
              {hash === '#workspace-dialogs'
                ? <Navigate to={{ pathname: '/dialogs', search: themeSearch }} replace />
                : <WorkspacePage />}
            </ProtectedRoute>
          }
        />
        <Route
          path="/dialogs"
          element={
            <ProtectedRoute loginHref={loginHref}>
              <DialogsPage />
            </ProtectedRoute>
          }
        />
        <Route path="/settings" element={<ProtectedRoute loginHref={loginHref}><ProfilePage /></ProtectedRoute>} />
        <Route path="/access" element={<ProtectedRoute loginHref={loginHref} adminOnly><AccessPage /></ProtectedRoute>} />
        <Route path="/reports" element={<ProtectedRoute loginHref={loginHref}><ReportsPage /></ProtectedRoute>} />
        <Route path="/dashboards" element={<Navigate to={'/reports' + themeSearch} replace />} />
        <Route path="/dashboards/:id" element={<DashboardRedirect />} />
        <Route path="/usage" element={<ProtectedRoute loginHref={loginHref}><UsagePage /></ProtectedRoute>} />
        <Route path="/export" element={<main><ResultExport /></main>} />
        <Route path="*" element={<Navigate to={homeHref} replace />} />
      </Routes>
    </div>
  );
}
