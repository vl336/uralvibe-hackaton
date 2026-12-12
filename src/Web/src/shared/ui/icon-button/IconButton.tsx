import type { ComponentProps } from 'react';
import { Icon } from '../icon/Icon';
import styles from './IconButton.module.css';

type IconButtonProps = Omit<ComponentProps<'button'>, 'children' | 'aria-label'> & {
  'aria-label': string;
} & (
  | { icon: 'send' | 'more'; compact?: boolean }
  | { icon: 'close' | 'eye' | 'eye-off'; compact?: never }
);

export function IconButton({
  icon,
  compact = false,
  type = 'button',
  className,
  ...props
}: IconButtonProps) {
  return (
    <button
      {...props}
      type={type}
      className={[styles.button, className].filter(Boolean).join(' ')}
      data-icon={icon}
      data-compact={compact || undefined}
    >
      {icon === 'send' || icon === 'eye' || icon === 'eye-off' ? (
        <Icon name={icon} />
      ) : (
        <span aria-hidden="true">{icon === 'more' ? '···' : '×'}</span>
      )}
    </button>
  );
}
