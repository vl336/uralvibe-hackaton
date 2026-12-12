import { useState } from 'react';
import { useLocation, useNavigate } from 'react-router';
import { useAuth } from '@/features/auth';
import grain from '@/shared/styles/page-grain.module.css';
import { Button } from '@/shared/ui/button/Button';
import styles from './HomePage.module.css';

export function HomePage() {
  const { user, logout } = useAuth();
  const { search } = useLocation();
  const navigate = useNavigate();
  const [isLoggingOut, setIsLoggingOut] = useState(false);

  async function handleLogout() {
    if (isLoggingOut) return;
    setIsLoggingOut(true);
    try {
      await logout();
    } catch {
      // AuthProvider clears local session even if logout request fails.
    } finally {
      setIsLoggingOut(false);
    }
  }

  return (
    <main className={`${styles.page} ${grain.grain}`}>
      <section className={styles.card} aria-label="Активная сессия">
        <h1 className={styles.heading}>Metron</h1>
        {user && (
          <div className={styles.meta}>
            <span className={styles.name}>{user.name}</span>
            <span>{user.email}</span>
            <span>Роль: {user.role}</span>
          </div>
        )}
        <Button onClick={() => void navigate({ pathname: '/workspace', search })}>
          Рабочая область
        </Button>
        <Button variant="secondary" onClick={handleLogout} disabled={isLoggingOut}>
          {isLoggingOut ? 'Выход…' : 'Выйти'}
        </Button>
      </section>
    </main>
  );
}
