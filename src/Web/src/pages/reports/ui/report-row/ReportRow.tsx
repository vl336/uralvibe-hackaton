import type { ReportSummary } from '@/entities/report';
import reportIcon from '@/shared/assets/icons/report.svg';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import starFilled from '../../assets/star-filled.svg';
import star from '../../assets/star.svg';
import { formatReportCount } from '../../model/report-history';
import styles from './ReportRow.module.css';

type Props = {
  report: ReportSummary;
  onToggleFavorite: () => void;
  onOpen: () => void;
};

export function ReportRow({ report, onToggleFavorite, onOpen }: Props) {
  const { title, view, rows, author, updated, scope, isFavorite, capabilities } = report;
  const parts = updated.split('-');
  const formattedUpdated = parts.length === 3 ? `${parts[2]}.${parts[1]}.${parts[0]}` : updated;
  const favoriteLabel = isFavorite ? 'Убрать из избранного' : 'В избранное';
  const accessLabel = scope === 'owned' ? 'Владелец' : capabilities.canEdit ? 'Редактирование' : 'Просмотр';

  return (
    <tr className={styles.row}>
      <td>
        <button type="button" className={styles.identity} onClick={onOpen}>
          <span className={styles.badge}><img src={reportIcon} alt="" /></span>
          <span className={styles.name}>
            <span>{title}</span>
            <span className={styles.caption}>{view} · {formatReportCount(rows, ['строка', 'строки', 'строк'])}</span>
          </span>
        </button>
      </td>
      <td>{author}</td>
      <td><time dateTime={updated}>{formattedUpdated}</time></td>
      <td>{accessLabel}</td>
      <td>
        <div className={styles.actions}>
          <button
            className={styles.favorite} type="button" aria-label={`Избранное: ${title}`}
            title={favoriteLabel} aria-pressed={isFavorite} onClick={onToggleFavorite}
          >
            <img src={isFavorite ? starFilled : star} alt="" />
          </button>
          <ActionMenu compact align="end" label={`Действия: ${title}`} items={[
            { id: 'open', label: 'Открыть отчёт', onSelect: onOpen },
            { id: 'favorite', label: favoriteLabel, onSelect: onToggleFavorite },
          ]} />
        </div>
      </td>
    </tr>
  );
}
