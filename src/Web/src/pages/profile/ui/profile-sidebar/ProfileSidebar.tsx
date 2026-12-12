import { useState } from 'react';
import { Link } from 'react-router';
import grain from '@/shared/styles/page-grain.module.css';
import chevron from '../../assets/chevron-left.svg';
import home from '../../assets/home.svg';
import message from '../../assets/message.svg';
import report from '../../assets/report.svg';
import settings from '../../assets/settings.svg';
import togglePaper from '../../assets/toggle-paper.svg';
import toggleWhite from '../../assets/toggle-white.svg';
import { demoProfile } from '../../model/demo-profile';
import styles from './ProfileSidebar.module.css';

const items = [
  { title: 'Главная', icon: home, pathname: '/workspace' },
  { title: 'Диалоги', icon: message, pathname: '/workspace', hash: '#workspace-chat' },
  { title: 'Отчёты', icon: report, pathname: '/workspace', hash: '#workspace-report' },
  { title: 'Настройки', icon: settings, pathname: '/settings' },
];

export function ProfileSidebar({ white, search }: { white: boolean; search: string }) {
  const [expanded, setExpanded] = useState(true);

  return (
    <aside className={`${styles.sidebar} ${grain.grain}`} data-expanded={expanded}>
      <Link to={{ pathname: '/workspace', search }} className={styles.brand} aria-label="Metron">
        <span className={styles.wordmark}>Metron.</span><span className={styles.shortMark}>M.</span>
      </Link>
      <button
        type="button"
        className={styles.toggle}
        aria-label={expanded ? 'Свернуть навигацию' : 'Развернуть навигацию'}
        aria-expanded={expanded}
        aria-controls="profile-navigation"
        onClick={() => setExpanded(!expanded)}
      >
        <img className={styles.toggleBackground} alt="" src={white ? toggleWhite : togglePaper} />
        <img className={styles.arrow} alt="" src={chevron} />
      </button>
      <nav className={styles.navigation} id="profile-navigation" aria-label="Навигация Metron">
        {items.map(({ title, icon, pathname, hash }) => (
          <Link
            key={title}
            className={styles.link}
            to={{ pathname, search, hash }}
            aria-label={title}
            aria-current={pathname === '/settings' ? 'page' : undefined}
          >
            <img src={icon} alt="" /><span>{title}</span>
          </Link>
        ))}
      </nav>
      <p className={styles.role}>{demoProfile.role}</p>
    </aside>
  );
}
