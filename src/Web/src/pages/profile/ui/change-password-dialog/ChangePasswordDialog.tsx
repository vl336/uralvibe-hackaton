import { useEffect, useRef, useState, type FormEvent } from 'react';
import {
  changePasswordRequest,
  mapAuthApiError,
  removeFieldError,
  useAuth,
  validateChangePasswordInput,
  type AuthFieldName,
  type AuthFormErrors,
} from '@/features/auth';
import { Button } from '@/shared/ui/button/Button';
import { TextField } from '@/shared/ui/text-field/TextField';
import styles from './ChangePasswordDialog.module.css';

type ChangePasswordDialogProps = {
  open: boolean;
  onClose: () => void;
  onSuccess: () => void;
};

export function ChangePasswordDialog({ open, onClose, onSuccess }: ChangePasswordDialogProps) {
  const { getAccessToken } = useAuth();
  const dialogRef = useRef<HTMLDialogElement>(null);
  const formRef = useRef<HTMLFormElement>(null);
  const [errors, setErrors] = useState<AuthFormErrors>({});
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [formKey, setFormKey] = useState(0);

  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) return;

    if (open && !dialog.open) {
      formRef.current?.reset();
      setErrors({});
      setFormKey((prev) => prev + 1);
      dialog.showModal();
    } else if (!open && dialog.open) {
      dialog.close();
    }
  }, [open]);

  function clearFieldError(field: AuthFieldName) {
    setErrors((prev) => removeFieldError(prev, field));
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (isSubmitting) return;
    const formData = new FormData(event.currentTarget);
    const currentPassword = String(formData.get('currentPassword') ?? '');
    const newPassword = String(formData.get('newPassword') ?? '');
    const passwordConfirmation = String(formData.get('passwordConfirmation') ?? '');

    const validationErrors = validateChangePasswordInput({
      currentPassword,
      newPassword,
      passwordConfirmation,
    });
    if (validationErrors) {
      setErrors(validationErrors);
      return;
    }

    setIsSubmitting(true);
    setErrors({});

    try {
      const accessToken = await getAccessToken();
      if (!accessToken) {
        setErrors({ form: 'Сессия истекла. Войдите снова.' });
        return;
      }

      await changePasswordRequest({ currentPassword, newPassword }, accessToken);
      formRef.current?.reset();
      onSuccess();
      onClose();
    } catch (error) {
      setErrors(mapAuthApiError(error));
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <dialog
      ref={dialogRef}
      className={styles.dialog}
      aria-labelledby="change-password-title"
      onCancel={(event) => {
        if (isSubmitting) event.preventDefault();
      }}
      onClose={onClose}
    >
      <form key={formKey} ref={formRef} className={styles.form} noValidate onSubmit={(event) => void handleSubmit(event)}>
        <div className={styles.header}>
          <h2 id="change-password-title">Смена пароля</h2>
          <p>Введите текущий пароль и задайте новый от 12 до 128 символов.</p>
        </div>
        {errors.form && (
          <p className={styles.formError} role="alert">
            {errors.form}
          </p>
        )}
        <TextField
          label="Текущий пароль"
          placeholder="Введите текущий пароль"
          name="currentPassword"
          type="password"
          autoComplete="current-password"
          disabled={isSubmitting}
          error={errors.fields?.currentPassword}
          onChange={() => clearFieldError('currentPassword')}
          passwordToggle
        />
        <TextField
          label="Новый пароль"
          placeholder="Минимум 12 символов"
          name="newPassword"
          type="password"
          autoComplete="new-password"
          disabled={isSubmitting}
          error={errors.fields?.newPassword}
          onChange={() => clearFieldError('newPassword')}
          passwordToggle
        />
        <TextField
          label="Повторите новый пароль"
          placeholder="Введите новый пароль ещё раз"
          name="passwordConfirmation"
          type="password"
          autoComplete="new-password"
          disabled={isSubmitting}
          error={errors.fields?.passwordConfirmation}
          onChange={() => clearFieldError('passwordConfirmation')}
          passwordToggle
        />
        <div className={styles.actions}>
          <Button variant="secondary" size="compact" disabled={isSubmitting} onClick={onClose}>
            Отмена
          </Button>
          <Button type="submit" size="compact" disabled={isSubmitting}>
            {isSubmitting ? 'Сохранение…' : 'Сохранить пароль'}
          </Button>
        </div>
      </form>
    </dialog>
  );
}
