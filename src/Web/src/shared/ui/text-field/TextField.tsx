import { useId, useState, type ComponentProps, type ReactNode } from 'react';
import { IconButton } from '../icon-button/IconButton';
import styles from './TextField.module.css';

type TextFieldProps = ComponentProps<'input'> & {
  label: string;
  leadingIcon?: ReactNode;
  passwordToggle?: boolean;
  compact?: boolean;
};

export function TextField({
  label,
  leadingIcon,
  passwordToggle = false,
  compact = false,
  className,
  id,
  type = 'text',
  disabled,
  ...props
}: TextFieldProps) {
  const generatedId = useId();
  const fieldId = id ?? generatedId;
  const [passwordVisible, setPasswordVisible] = useState(false);
  const canTogglePassword = type === 'password' && passwordToggle;

  return (
    <div className={[styles.field, className].filter(Boolean).join(' ')} data-compact={compact || undefined}>
      <label className={styles.label} htmlFor={fieldId}>{label}</label>
      <div className={styles.control} data-disabled={disabled || undefined}>
        {leadingIcon && <span className={styles.icon} aria-hidden="true">{leadingIcon}</span>}
        <input
          {...props}
          className={styles.input}
          disabled={disabled}
          id={fieldId}
          type={canTogglePassword && passwordVisible ? 'text' : type}
        />
        {canTogglePassword && (
          <IconButton
            icon={passwordVisible ? 'eye' : 'eye-off'}
            aria-label="Показать пароль"
            aria-controls={fieldId}
            aria-pressed={passwordVisible}
            disabled={disabled}
            onClick={() => setPasswordVisible((visible) => !visible)}
          />
        )}
      </div>
    </div>
  );
}
