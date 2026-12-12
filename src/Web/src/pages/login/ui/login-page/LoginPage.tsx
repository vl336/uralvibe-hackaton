import { useState, type FormEvent } from 'react';
import { useLocation, useNavigate } from 'react-router';
import {
  mapAuthApiError,
  useAuth,
  validateLoginInput,
  type AuthFieldName,
  type AuthFormErrors,
} from '@/features/auth';
import { Button } from '@/shared/ui/button/Button';
import { Icon } from '@/shared/ui/icon/Icon';
import { TextField } from '@/shared/ui/text-field/TextField';
import { TextLink } from '@/shared/ui/text-link/TextLink';
import { AuthLayout } from '@/widgets/auth-layout';
import styles from './LoginPage.module.css';

type LoginLocationState = {
  notice?: string;
};

export function LoginPage({
  registrationHref,
  successHref,
}: {
  registrationHref: string;
  successHref: string;
}) {
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const locationState = location.state as LoginLocationState | null;
  const [errors, setErrors] = useState<AuthFormErrors>({});
  const [isSubmitting, setIsSubmitting] = useState(false);

  function clearFieldError(field: AuthFieldName) {
    setErrors((prev) => {
      if (!prev.form && !prev.fields?.[field]) {
        return prev;
      }
      const nextFields = prev.fields ? { ...prev.fields } : undefined;
      if (nextFields) {
        delete nextFields[field];
      }
      return {
        fields: nextFields && Object.keys(nextFields).length > 0 ? nextFields : undefined,
      };
    });
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (isSubmitting) return;

    const formData = new FormData(event.currentTarget);
    const email = String(formData.get('email') ?? '');
    const password = String(formData.get('password') ?? '');

    const validationErrors = validateLoginInput({ email, password });
    if (validationErrors) {
      setErrors(validationErrors);
      return;
    }

    setErrors({});
    setIsSubmitting(true);
    try {
      await login({ email, password });
      navigate(successHref, { replace: true });
    } catch (error) {
      setErrors(mapAuthApiError(error));
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <AuthLayout
      title="Вход в аккаунт"
      onSubmit={handleSubmit}
      fields={
        <>
          <TextField
            label="Рабочая почта"
            placeholder="name@company.ru"
            name="email"
            type="email"
            autoComplete="username"
            leadingIcon={<Icon name="mail" />}
            disabled={isSubmitting}
            error={errors.fields?.email}
            onChange={() => clearFieldError('email')}
            required
          />
          <TextField
            label="Пароль"
            placeholder="Введите пароль"
            name="password"
            type="password"
            autoComplete="current-password"
            leadingIcon={<Icon name="lock" />}
            disabled={isSubmitting}
            error={errors.fields?.password}
            onChange={() => clearFieldError('password')}
            passwordToggle
            required
          />
        </>
      }
      footer={
        <>
          <span>Нет аккаунта?</span>
          <TextLink href={registrationHref}>Создать аккаунт</TextLink>
        </>
      }
    >
      <Button type="submit" fullWidth disabled={isSubmitting}>
        {isSubmitting ? 'Вход…' : 'Войти'}
      </Button>
      {errors.form && (
        <p className={styles.message} role="alert">
          {errors.form}
        </p>
      )}
      {!errors.form && locationState?.notice && (
        <p className={styles.notice} role="status">
          {locationState.notice}
        </p>
      )}
    </AuthLayout>
  );
}
