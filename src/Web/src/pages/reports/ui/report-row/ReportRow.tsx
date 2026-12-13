import { ReportFavoriteButton, type ReportSummary } from '@/entities/report';
import reportIcon from '@/shared/assets/icons/report.svg';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import { formatReportCount } from '../../model/report-history';
import styles from './ReportRow.module.css';

type Props = {
  report: ReportSummary;
  pending: boolean;
  onToggleFavorite: () => void;
  onOpen: () => void;
  onDelete: () => void;
};

export function ReportRow({ report, pending, onToggleFavorite, onOpen, onDelete }: Props) {
  const { title, view, rows, author, updated, scope, isFavorite, capabilities } = report;
  const parts = updated.split('-');
  const formattedUpdated = parts.length === 3 ? `${parts[2]}.${parts[1]}.${parts[0]}` : updated;
  const accessLabel = scope === 'owned' ? 'Владелец' : capabilities.canEdit ? 'Редактирование' : 'Просмотр';

  return (
    <tr className={styles.row}>
      <td>
        <button type="button" className={styles.identity} disabled={pending} onClick={onOpen}>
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
          <ReportFavoriteButton title={title} isFavorite={isFavorite} onToggle={onToggleFavorite} disabled={pending} />
          <ActionMenu compact align="end" label={`Действия: ${title}`} items={[
            { id: 'open', label: 'Открыть отчёт', disabled: pending, onSelect: onOpen },
            { id: 'favorite', label: isFavorite ? 'Убрать из избранного' : 'В избранное', disabled: pending, onSelect: onToggleFavorite },
            ...(scope === 'owned' && capabilities.canEdit
              ? [{ id: 'delete', label: 'Удалить отчёт', disabled: pending, onSelect: onDelete }] : []),
          ]} />
        </div>
      </td>
    </tr>
  );
}
