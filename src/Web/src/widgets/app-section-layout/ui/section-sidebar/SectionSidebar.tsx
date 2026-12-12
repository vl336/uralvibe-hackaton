import { useState } from 'react';
import { Link } from 'react-router';
import report from '@/shared/assets/icons/report.svg';
import grain from '@/shared/styles/page-grain.module.css';
import chevron from '../../assets/chevron-left.svg';
import home from '../../assets/home.svg';
import message from '../../assets/message.svg';
import settings from '../../assets/settings.svg';
import togglePaper from '../../assets/toggle-paper.svg';
import toggleWhite from '../../assets/toggle-white.svg';
import styles from './SectionSidebar.module.css';

const items = [
  { title: 'Главная', icon: home, pathname: '/workspace' },
  { title: 'Диалоги', icon: message, pathname: '/workspace', hash: '#workspace-chat' },
  { title: 'Отчёты', icon: report, pathname: '/reports' },
  { title: 'Настройки', icon: settings, pathname: '/settings' },
];

type Props = { section: 'reports' | 'settings'; white: boolean; role: string };

export function SectionSidebar({ section, white, role }: Props) {
  const [expanded, setExpanded] = useState(true);
  const search = white ? '?theme=white' : '';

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
        aria-controls="section-navigation"
        onClick={() => setExpanded(!expanded)}
      >
        <img className={styles.toggleBackground} alt="" src={white ? toggleWhite : togglePaper} />
        <img className={styles.arrow} alt="" src={chevron} />
      </button>
      <nav className={styles.navigation} id="section-navigation" aria-label="Навигация Metron">
        {items.map(({ title, icon, pathname, hash }) => (
          <Link
            key={title}
            className={styles.link}
            to={{ pathname, search, hash }}
            aria-label={title}
            aria-current={pathname === `/${section}` ? 'page' : undefined}
          >
            <img src={icon} alt="" /><span>{title}</span>
          </Link>
        ))}
      </nav>
      <p className={styles.role}>{role}</p>
    </aside>
  );
}
