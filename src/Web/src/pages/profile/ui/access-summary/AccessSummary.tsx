import paper from '../../assets/access-paper.png';
import check from '../../assets/check.svg';
import lock from '../../assets/lock.svg';
import { demoProfile } from '../../model/demo-profile';
import { ProfileCard } from '../profile-card/ProfileCard';
import styles from './AccessSummary.module.css';

export function AccessSummary() {
  return (
    <ProfileCard title="Мои права доступа" paper={paper} className={styles.access}>
      <p className={styles.caption}>Какие данные агент может использовать от вашего имени.</p>
      <ul className={styles.permissions}>
        {demoProfile.permissions.map(({ title, description, allowed }) => (
          <li key={title}>
            <span className={styles.icon}><img src={allowed ? check : lock} alt="" /></span>
            <div>
              <p className={styles.title}>{title}</p>
              <p className={styles.caption}>{description}</p>
            </div>
          </li>
        ))}
      </ul>
      <p className={styles.caption}>Если нужны дополнительные права, обратитесь к администратору.</p>
    </ProfileCard>
  );
}
