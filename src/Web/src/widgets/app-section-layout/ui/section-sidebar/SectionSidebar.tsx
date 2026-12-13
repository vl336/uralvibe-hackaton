import { useId, useState } from 'react';
import { Link } from 'react-router';
import { getUserRoleLabel } from '@/entities/user';
import { useAuth } from '@/features/auth';
import lock from '@/shared/assets/icons/lock.svg';
import report from '@/shared/assets/icons/report.svg';
import grain from '@/shared/styles/page-grain.module.css';
import chevron from '../../assets/chevron-left.svg';
import dashboard from '../../assets/dashboard.svg';
import home from '../../assets/home.svg';
import message from '../../assets/message.svg';
import settings from '../../assets/settings.svg';
import togglePaper from '../../assets/toggle-paper.svg';
import toggleWhite from '../../assets/toggle-white.svg';
import usage from '../../assets/usage.svg';
import styles from './SectionSidebar.module.css';

const items = [
  { section: 'workspace', title: 'Главная', icon: home, pathname: '/' },
  { section: 'dialogs', title: 'Диалоги', icon: message, pathname: '/dialogs' },
  { section: 'reports', title: 'Отчёты', icon: report, pathname: '/reports' },
  { section: 'dashboards', title: 'Дашборды', icon: dashboard, pathname: '/dashboards' },
  { section: 'usage', title: 'Статистика', icon: usage, pathname: '/usage' },
  { section: 'access', title: 'Роли и доступы', icon: lock, pathname: '/access' },
  { section: 'settings', title: 'Настройки', icon: settings, pathname: '/settings' },
] as const;

const collapsedKey = 'metron.sidebar-collapsed';

type Props = {
  section: (typeof items)[number]['section'];
  white: boolean;
  role: string;
};

function readExpanded() {
  try {
    return sessionStorage.getItem(collapsedKey) !== 'true';
  } catch {
    return true;
  }
}

export function SectionSidebar({ section, white, role }: Props) {
  const { user } = useAuth();
  const [expanded, setExpanded] = useState(readExpanded);
  const navigationId = useId();
  const search = white ? '?theme=white' : '';
  const visibleItems = items.filter((item) => (
    (item.section !== 'access' || user?.role === 'ADMIN')
    && (item.section !== 'usage' || user?.canViewUsage)
  ));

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
        {visibleItems.map((item) => (
          <Link
            key={item.section}
            className={styles.link}
            to={{ pathname: item.pathname, search }}
            aria-label={item.title}
            aria-current={item.section === section ? 'page' : undefined}
          >
            <img src={item.icon} alt="" /><span>{item.title}</span>
          </Link>
        ))}
      </nav>
      <p className={styles.role}>{getUserRoleLabel(role)}</p>
    </aside>
  );
}
