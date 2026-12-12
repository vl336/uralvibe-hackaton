import { lazy, Suspense } from 'react';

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
    <main>
      <h1>Metron</h1>
    </main>
  );
}
