import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from '../ui/app/App';
import '../styles/index.css';

const root = document.getElementById('root');

if (!root) {
  throw new Error('В HTML отсутствует корневой элемент приложения.');
}

createRoot(root).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
