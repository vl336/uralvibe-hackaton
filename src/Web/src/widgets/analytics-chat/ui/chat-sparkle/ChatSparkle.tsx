import styles from './ChatSparkle.module.css';

type Props = {
  active?: boolean;
  size?: number;
};

export function ChatSparkle({ active = false, size = 30 }: Props) {
  return (
    <svg
      className={styles.icon}
      width={size}
      height={size}
      viewBox="0 0 30 30"
      fill="currentColor"
      aria-hidden="true"
    >
      <path d="M13 1C14 9 17 12 25 13C17 14 14 17 13 25C12 17 9 14 1 13C9 12 12 9 13 1Z" />
      <path
        className={active ? styles.twinkle : undefined}
        d="M25 0C25.5 3 26.5 4 30 5C26.5 5.5 25.5 6.5 25 10C24.5 6.5 23.5 5.5 20 5C23.5 4 24.5 3 25 0Z"
      />
    </svg>
  );
}
