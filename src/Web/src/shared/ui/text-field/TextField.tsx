import { useId, useState, type ComponentProps, type ReactNode } from 'react';
import { IconButton } from '../icon-button/IconButton';
import styles from './TextField.module.css';

type TextFieldProps = ComponentProps<'input'> & {
  label: string;
  leadingIcon?: ReactNode;
  passwordToggle?: boolean;
  compact?: boolean;
  error?: string;
};

export function TextField({
  label,
  leadingIcon,
  passwordToggle = false,
  compact = false,
  error,
  className,
  id,
  type = 'text',
  disabled,
  'aria-describedby': ariaDescribedBy,
  'aria-invalid': ariaInvalid,
  ...props
}: TextFieldProps) {
  const generatedId = useId();
  const fieldId = id ?? generatedId;
  const errorId = `${fieldId}-error`;
  const [passwordVisible, setPasswordVisible] = useState(false);
  const canTogglePassword = type === 'password' && passwordToggle;
  const describedBy = [ariaDescribedBy, error ? errorId : undefined].filter(Boolean).join(' ') || undefined;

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
          aria-invalid={error ? true : ariaInvalid}
          aria-describedby={describedBy}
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
      {error && (
        <p id={errorId} className={styles.error} role="alert">
          {error}
        </p>
      )}
    </div>
  );
}
