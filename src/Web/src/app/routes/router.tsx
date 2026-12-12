import type { ReactNode } from 'react';
import { Navigate, Route, Routes, useLocation, useSearchParams } from 'react-router';
import { useAuth } from '@/features/auth';
import { ResultExport } from '@/features/export-result';
import { AccessPage } from '@/pages/access';
import { DialogsPage } from '@/pages/dialogs';
import { HomePage } from '@/pages/home';
import { LoginPage } from '@/pages/login';
import { ProfilePage } from '@/pages/profile';
import { RegistrationPage } from '@/pages/registration';
import { ReportsPage } from '@/pages/reports';
import { WorkspacePage } from '@/pages/workspace';

function SessionLoading() {
  return (
    <main aria-busy="true" aria-label="Проверка сессии" style={{ minBlockSize: '100svh', background: 'var(--surface-page)' }} />
  );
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
  const { search } = useLocation();
  if (status === 'loading') {
    return <SessionLoading />;
  }
  if (status === 'unauthenticated') {
    return <Navigate to={loginHref} replace />;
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
  const loginHref = `/login${themeSearch}`;
  const registrationHref = `/registration${themeSearch}`;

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
            <GuestOnlyRoute homeHref={homeHref}>
              <LoginPage registrationHref={registrationHref} successHref={homeHref} />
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
        <Route path="/export" element={<main><ResultExport /></main>} />
        <Route path="*" element={<Navigate to={homeHref} replace />} />
      </Routes>
    </div>
  );
}
