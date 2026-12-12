import { Navigate, Route, Routes, useSearchParams } from 'react-router';
import { ResultExport } from '@/features/export-result';
import { LoginPage } from '@/pages/login';
import { RegistrationPage } from '@/pages/registration';
import { WorkspacePage } from '@/pages/workspace';

export function AppRouter() {
  const [params] = useSearchParams();
  const theme = params.get('theme') === 'white' ? 'white' : 'paper';
  const themeSearch = params.get('theme') === theme ? `?theme=${theme}` : '';

  return (
    <div data-theme={theme}>
      <Routes>
        <Route index element={<Navigate to={`/login${themeSearch}`} replace />} />
        <Route path="/login" element={<LoginPage registrationHref={`/registration${themeSearch}`} />} />
        <Route path="/registration" element={<RegistrationPage loginHref={`/login${themeSearch}`} />} />
        <Route path="/workspace" element={<WorkspacePage />} />
        <Route path="/export" element={<main><ResultExport /></main>} />
      </Routes>
    </div>
  );
}
