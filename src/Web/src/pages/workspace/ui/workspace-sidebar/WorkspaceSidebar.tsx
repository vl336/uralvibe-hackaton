import { useState } from 'react';
import grain from '@/shared/styles/page-grain.module.css';
import chevron from '../../assets/chevron-left.svg';
import history from '../../assets/history.svg';
import home from '../../assets/home.svg';
import report from '../../assets/report.svg';
import settings from '../../assets/settings.svg';
import togglePaper from '../../assets/sidebar-toggle.svg';
import toggleWhite from '../../assets/sidebar-toggle-white.svg';
import styles from './WorkspaceSidebar.module.css';

type Props = {
  white: boolean;
  chatOpen: boolean;
  onToggleChat: () => void;
  onReport: () => void;
  onTheme: () => void;
};

export function WorkspaceSidebar({ white, chatOpen, onToggleChat, onReport, onTheme }: Props) {
  const [expanded, setExpanded] = useState(false);

  return (
    <nav className={`${styles.sidebar} ${grain.grain}`} data-expanded={expanded} aria-label="Навигация Metron">
      <a className={styles.logo} aria-label="Metron" href={white ? '/?theme=white' : '/'}>M.</a>
      <button type="button" className={styles.toggle} aria-label="Развернуть навигацию" aria-expanded={expanded} onClick={() => setExpanded(!expanded)}>
        <img alt="" className={styles.toggleBackground} src={white ? toggleWhite : togglePaper} />
        <img alt="" className={styles.arrow} src={chevron} />
      </button>
      <div className={styles.items}>
        <a className={styles.item} data-selected href={white ? '/?theme=white' : '/'} aria-label="Главная">
          <img alt="" src={home} /><span>Главная</span>
        </a>
        <button type="button" className={styles.item} aria-label={chatOpen ? 'Скрыть чат' : 'Показать чат'}
          aria-controls="workspace-chat" aria-expanded={chatOpen} onClick={onToggleChat}>
          <img alt="" src={history} /><span>Чат</span>
        </button>
        <button type="button" className={styles.item} aria-label="Отчёт" onClick={onReport}>
          <img alt="" src={report} /><span>Отчёт</span>
        </button>
        <button type="button" className={styles.item} aria-label={white ? 'Включить тему Paper' : 'Включить тему White'} onClick={onTheme}>
          <img alt="" src={settings} /><span>Тема</span>
        </button>
      </div>
    </nav>
  );
}
