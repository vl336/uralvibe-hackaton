import { useState, type FormEvent } from 'react';
import {
  forgotPasswordRequest,
  mapAuthApiError,
  removeFieldError,
  validateForgotPasswordInput,
  type AuthFieldName,
  type AuthFormErrors,
} from '@/features/auth';
import { Button } from '@/shared/ui/button/Button';
import { Icon } from '@/shared/ui/icon/Icon';
import { TextField } from '@/shared/ui/text-field/TextField';
import { TextLink } from '@/shared/ui/text-link/TextLink';
import { AuthLayout } from '@/widgets/auth-layout';
import styles from './ForgotPasswordPage.module.css';

export function ForgotPasswordPage({ loginHref }: { loginHref: string }) {
  const [errors, setErrors] = useState<AuthFormErrors>({});
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [sentNotice, setSentNotice] = useState<string | null>(null);

  function clearFieldError(field: AuthFieldName) {
    setErrors((prev) => removeFieldError(prev, field));
    if (sentNotice) {
      setSentNotice(null);
    }
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (isSubmitting) return;

    const formData = new FormData(event.currentTarget);
    const email = String(formData.get('email') ?? '');

    const validationErrors = validateForgotPasswordInput({ email });
    if (validationErrors) {
      setErrors(validationErrors);
      return;
    }

    setErrors({});
    setSentNotice(null);
    setIsSubmitting(true);
    try {
      await forgotPasswordRequest(email.trim());
      setSentNotice(
        'Если учётная запись с таким адресом существует, мы отправили письмо со ссылкой для сброса пароля.',
      );
    } catch (error) {
      setErrors(mapAuthApiError(error));
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <AuthLayout
      title="Восстановление пароля"
      onSubmit={handleSubmit}
      fields={
        <TextField
          label="Рабочая почта"
          placeholder="name@company.ru"
          name="email"
          type="email"
          autoComplete="email"
          leadingIcon={<Icon name="mail" />}
          disabled={isSubmitting}
          error={errors.fields?.email}
          onChange={() => clearFieldError('email')}
          required
        />
      }
      footer={
        <>
          <span>Вспомнили пароль?</span>
          <TextLink href={loginHref}>Вернуться ко входу</TextLink>
        </>
      }
    >
      <Button type="submit" fullWidth disabled={isSubmitting}>
        {isSubmitting ? 'Отправка…' : sentNotice ? 'Отправить повторно' : 'Отправить ссылку'}
      </Button>
      {errors.form && (
        <p className={styles.message} role="alert">
          {errors.form}
        </p>
      )}
      {!errors.form && sentNotice && (
        <p className={styles.notice} role="status">
          {sentNotice}
        </p>
      )}
    </AuthLayout>
  );
}
