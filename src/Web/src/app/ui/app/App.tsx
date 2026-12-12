import { lazy, Suspense } from 'react';
import { BrowserRouter } from 'react-router';
import { AuthProvider } from '@/features/auth';
import { AppRouter } from '../../routes/router';

const UiKitPreview = import.meta.env.DEV
  && new URLSearchParams(window.location.search).has('ui-kit')
  ? lazy(() => import('../ui-kit-preview/UiKitPreview'))
  : null;

const ChartsPreview = import.meta.env.DEV
  && new URLSearchParams(window.location.search).has('charts-preview')
  ? lazy(() => import('../ui-kit-preview/charts-preview/ChartsPreview'))
  : null;

export function App() {
  if (UiKitPreview) {
    return (
      <Suspense fallback={null}>
        <UiKitPreview />
      </Suspense>
    );
  }

  if (ChartsPreview) {
    return (
      <Suspense fallback={null}>
        <ChartsPreview />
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
