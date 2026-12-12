import { lazy, Suspense } from 'react';
import { BrowserRouter } from 'react-router';
import { AuthProvider } from '@/features/auth';
import { AppRouter } from '../../routes/router';

const UiKitPreview = import.meta.env.DEV
  && new URLSearchParams(window.location.search).has('ui-kit')
  ? lazy(() => import('../ui-kit-preview/UiKitPreview'))
  : null;

export function App() {
  if (UiKitPreview) {
    return (
      <Suspense fallback={null}>
        <UiKitPreview />
      </Suspense>
    );
  }

  return (
    <BrowserRouter>
      <AuthProvider>
        <AppRouter />
      </AuthProvider>
    </BrowserRouter>
  );
}
