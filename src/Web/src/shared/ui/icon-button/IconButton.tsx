import type { ComponentProps, ReactNode } from 'react';
import { Icon } from '../icon/Icon';
import styles from './IconButton.module.css';

type IconButtonProps = Omit<ComponentProps<'button'>, 'children' | 'aria-label'> & {
  'aria-label': string;
  iconContent?: ReactNode;
} & (
  | { icon: 'send' | 'more'; compact?: boolean }
  | { icon: 'close' | 'eye' | 'eye-off'; compact?: never }
);

export function IconButton({
  icon,
  iconContent,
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
      {iconContent ?? (icon === 'send' || icon === 'eye' || icon === 'eye-off' ? (
        <Icon name={icon} />
      ) : (
        <span aria-hidden="true">{icon === 'more' ? '···' : '×'}</span>
      ))}
    </button>
  );
}
