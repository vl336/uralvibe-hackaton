import starFilled from './star-filled.svg';
import star from './star.svg';
import styles from './ReportFavoriteButton.module.css';

type Props = {
  title: string;
  isFavorite: boolean;
  onToggle: () => void;
  disabled?: boolean;
  className?: string;
};

export function ReportFavoriteButton({ title, isFavorite, onToggle, disabled, className }: Props) {
  return (
    <button
      type="button"
      className={[styles.favorite, className].filter(Boolean).join(' ')}
      aria-label={`Избранное: ${title}`}
      title={isFavorite ? 'Убрать из избранного' : 'В избранное'}
      aria-pressed={isFavorite}
      disabled={disabled}
      onClick={onToggle}
    >
      <img src={isFavorite ? starFilled : star} alt="" />
    </button>
  );
}
