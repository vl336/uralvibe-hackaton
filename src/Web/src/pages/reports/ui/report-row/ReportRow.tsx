import reportIcon from '@/shared/assets/icons/report.svg';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import starFilled from '../../assets/star-filled.svg';
import star from '../../assets/star.svg';
import { formatReportCount, type ReportSummary } from '../../model/report-history';
import styles from './ReportRow.module.css';

type Props = {
  report: ReportSummary;
  favorite: boolean;
  onToggleFavorite: () => void;
  onOpen: () => void;
};

export function ReportRow({ report, favorite, onToggleFavorite, onOpen }: Props) {
  const { title, view, rows, author, updated, scope } = report;
  const [year, month, day] = updated.split('-');
  const favoriteLabel = favorite ? 'Убрать из избранного' : 'В избранное';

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
      <td><time dateTime={updated}>{day}.{month}.{year}</time></td>
      <td>{scope === 'owned' ? 'Владелец' : 'Просмотр'}</td>
      <td>
        <div className={styles.actions}>
          <button
            className={styles.favorite} type="button" aria-label={`Избранное: ${title}`}
            title={favoriteLabel} aria-pressed={favorite} onClick={onToggleFavorite}
          >
            <img src={favorite ? starFilled : star} alt="" />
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
