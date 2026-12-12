import { useId, useState, type Ref } from 'react';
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
  { section: 'workspace', title: 'Главная', icon: home, pathname: '/workspace' },
  { section: 'dialogs', title: 'Диалоги', icon: message, pathname: '/workspace', hash: '#workspace-chat' },
  { section: 'reports', title: 'Отчёты', icon: report, pathname: '/reports' },
  { section: 'settings', title: 'Настройки', icon: settings, pathname: '/settings' },
] as const;

const collapsedKey = 'metron.sidebar-collapsed';

type Props = {
  section: 'workspace' | 'reports' | 'settings';
  white: boolean;
  role: string;
  chat?: {
    open: boolean;
    onToggle: () => void;
    buttonRef: Ref<HTMLButtonElement>;
  };
};

function readExpanded() {
  try {
    return sessionStorage.getItem(collapsedKey) !== 'true';
  } catch {
    return true;
  }
}

export function SectionSidebar({ section, white, role, chat }: Props) {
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
      <Link to={{ pathname: '/workspace', search }} className={styles.brand} aria-label="Metron">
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
          const content = <><img src={item.icon} alt="" /><span>{item.title}</span></>;
          if (item.section === 'dialogs' && chat) {
            return (
              <button
                key={item.section}
                ref={chat.buttonRef}
                className={styles.link}
                type="button"
                aria-label={item.title}
                aria-controls="workspace-chat"
                aria-expanded={chat.open}
                onClick={chat.onToggle}
              >
                {content}
              </button>
            );
          }
          return (
            <Link
              key={item.section}
              className={styles.link}
              to={{ pathname: item.pathname, search, hash: 'hash' in item ? item.hash : undefined }}
              aria-label={item.title}
              aria-current={item.section === section ? 'page' : undefined}
            >
              {content}
            </Link>
          );
        })}
      </nav>
      <p className={styles.role}>{role}</p>
    </aside>
  );
}
