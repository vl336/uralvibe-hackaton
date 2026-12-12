import { useId, useState, type Ref } from 'react';
import { Link } from 'react-router';
import lock from '@/shared/assets/icons/lock.svg';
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
  { section: 'workspace', title: 'Главная', icon: home, pathname: '/' },
  { section: 'dialogs', title: 'Диалоги', icon: message, pathname: '/workspace', hash: '#workspace-dialogs' },
  { section: 'reports', title: 'Отчёты', icon: report, pathname: '/reports' },
  { section: 'access', title: 'Права доступа', icon: lock, pathname: '/access' },
  { section: 'settings', title: 'Настройки', icon: settings, pathname: '/settings' },
] as const;

const collapsedKey = 'metron.sidebar-collapsed';

type Props = {
  section: 'workspace' | 'reports' | 'access' | 'settings';
  white: boolean;
  role: string;
  dialogs?: {
    open: boolean;
    linkRef: Ref<HTMLAnchorElement>;
  };
};

function readExpanded() {
  try {
    return sessionStorage.getItem(collapsedKey) !== 'true';
  } catch {
    return true;
  }
}

export function SectionSidebar({ section, white, role, dialogs }: Props) {
  const [expanded, setExpanded] = useState(readExpanded);
  const navigationId = useId();
  const search = white ? '?theme=white' : '';

  function toggleExpanded() {
    setExpanded(!expanded);
    try {
      sessionStorage.setItem(collapsedKey, String(expanded));
    } catch {
      // The control remains available when browser storage is blocked.
    }
  }

  return (
    <aside className={`${styles.sidebar} ${grain.grain}`} data-expanded={expanded}>
      <Link to={{ pathname: '/', search }} className={styles.brand} aria-label="Metron">
        <span className={styles.wordmark}>Metron.</span><span className={styles.shortMark}>M.</span>
      </Link>
      <button
        type="button"
        className={styles.toggle}
        aria-label={expanded ? 'Свернуть навигацию' : 'Развернуть навигацию'}
        aria-expanded={expanded}
        aria-controls={navigationId}
        onClick={toggleExpanded}
      >
        <img className={styles.toggleBackground} alt="" src={white ? toggleWhite : togglePaper} />
        <img className={styles.arrow} alt="" src={chevron} />
      </button>
      <nav className={styles.navigation} id={navigationId} aria-label="Навигация Metron">
        {items.map((item) => {
          const historyControl = item.section === 'dialogs' ? dialogs : undefined;
          return (
            <Link
              key={item.section}
              ref={historyControl?.linkRef}
              className={styles.link}
              to={{ pathname: item.pathname, search, hash: !historyControl?.open && 'hash' in item ? item.hash : undefined }}
              aria-label={item.title}
              aria-expanded={historyControl?.open}
              aria-controls={historyControl?.open ? 'workspace-dialogs' : undefined}
              aria-current={item.section === section ? 'page' : undefined}
            >
              <img src={item.icon} alt="" /><span>{item.title}</span>
            </Link>
          );
        })}
      </nav>
      <p className={styles.role}>{role}</p>
    </aside>
  );
}
