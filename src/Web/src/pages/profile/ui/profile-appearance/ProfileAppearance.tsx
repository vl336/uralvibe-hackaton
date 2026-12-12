import paper from '../../assets/appearance-paper.png';
import { ProfileCard } from '../profile-card/ProfileCard';
import { ThemePreview } from '../theme-preview/ThemePreview';
import styles from './ProfileAppearance.module.css';

type Theme = 'paper' | 'white';

export function ProfileAppearance({ theme, onTheme }: { theme: Theme; onTheme: (theme: Theme) => void }) {
  return (
    <ProfileCard title="Внешний вид" paper={paper} className={styles.appearance}>
      <p className={styles.caption}>Выберите оформление рабочего пространства.</p>
      <fieldset className={styles.choices} aria-label="Тема оформления">
        {(['paper', 'white'] as const).map((option) => (
          <label className={styles.option} key={option}>
            <input type="radio" name="profile-theme" checked={theme === option} onChange={() => onTheme(option)} />
            <ThemePreview theme={option} />
            <span className={styles.label}>{option === 'paper' ? 'Paper' : 'White'}</span>
          </label>
        ))}
      </fieldset>
      <p className={styles.caption}>Тема меняет только оформление, а не доступ к данным.</p>
    </ProfileCard>
  );
}
