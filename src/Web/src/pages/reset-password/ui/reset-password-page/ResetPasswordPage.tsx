import { useEffect, useState, type FormEvent } from 'react';
import { useLocation, useNavigate, useSearchParams } from 'react-router';
import {
  mapAuthApiError,
  removeFieldError,
  resetPasswordRequest,
  useAuth,
  validateResetPasswordInput,
  type AuthFieldName,
  type AuthFormErrors,
} from '@/features/auth';
import { Button } from '@/shared/ui/button/Button';
import { Icon } from '@/shared/ui/icon/Icon';
import { TextField } from '@/shared/ui/text-field/TextField';
import { TextLink } from '@/shared/ui/text-link/TextLink';
import { AuthLayout } from '@/widgets/auth-layout';
import styles from './ResetPasswordPage.module.css';

export function ResetPasswordPage({
  loginHref,
  forgotPasswordHref,
}: {
  loginHref: string;
  forgotPasswordHref: string;
}) {
  const { status, logout } = useAuth();
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const location = useLocation();
  const [token, setToken] = useState(() => searchParams.get('token')?.trim() ?? '');
  const [tokenRejected, setTokenRejected] = useState(false);
  const [errors, setErrors] = useState<AuthFormErrors>({});
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    const queryToken = searchParams.get('token')?.trim() ?? '';
    if (!queryToken) return;

    setToken(queryToken);
    const nextParams = new URLSearchParams(searchParams);
    nextParams.delete('token');
    const nextSearch = nextParams.toString();
    navigate(`${location.pathname}${nextSearch ? `?${nextSearch}` : ''}`, { replace: true });
  }, [location.pathname, navigate, searchParams]);

  function clearFieldError(field: AuthFieldName) {
    setErrors((prev) => removeFieldError(prev, field));
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (isSubmitting) return;

    const formData = new FormData(event.currentTarget);
    const newPassword = String(formData.get('newPassword') ?? '');
    const passwordConfirmation = String(formData.get('passwordConfirmation') ?? '');

    const validationErrors = validateResetPasswordInput({
      token,
      newPassword,
      passwordConfirmation,
    });
    if (validationErrors) {
      setErrors(validationErrors);
      return;
    }

    setErrors({});
    setIsSubmitting(true);
    try {
      await resetPasswordRequest({ token, newPassword });
      if (status === 'authenticated') {
        await logout();
      }
      navigate(loginHref, {
        replace: true,
        state: { notice: 'Пароль обновлён. Войдите с новым паролем.' },
      });
    } catch (error) {
      const mapped = mapAuthApiError(error);
      if (error instanceof Error && 'code' in error && error.code === 'INVALID_OR_EXPIRED_RESET_TOKEN') {
        setTokenRejected(true);
      }
      setErrors(mapped);
    } finally {
      setIsSubmitting(false);
    }
  }

  const missingTokenError = !token
    ? 'Ссылка для сброса пароля недействительна или отсутствует.'
    : undefined;
  const isFormDisabled = isSubmitting || !token || tokenRejected;
  const formError = errors.form ?? missingTokenError;

  return (
    <AuthLayout
      title="Новый пароль"
      onSubmit={handleSubmit}
      fields={
        <>
          <TextField
            label="Новый пароль"
            placeholder="Не менее 12 символов"
            name="newPassword"
            type="password"
            autoComplete="new-password"
            leadingIcon={<Icon name="lock" />}
            disabled={isFormDisabled}
            error={errors.fields?.newPassword}
            onChange={() => clearFieldError('newPassword')}
            passwordToggle
            required
          />
          <TextField
            label="Повторите пароль"
            placeholder="Введите пароль ещё раз"
            name="passwordConfirmation"
            type="password"
            autoComplete="new-password"
            leadingIcon={<Icon name="lock" />}
            disabled={isFormDisabled}
            error={errors.fields?.passwordConfirmation}
            onChange={() => clearFieldError('passwordConfirmation')}
            passwordToggle
            required
          />
        </>
      }
      footer={
        <>
          <span>Вспомнили пароль?</span>
          <TextLink href={loginHref}>Вернуться ко входу</TextLink>
        </>
      }
    >
      <Button type="submit" fullWidth disabled={isFormDisabled}>
        {isSubmitting ? 'Сохранение…' : 'Сохранить пароль'}
      </Button>
      {formError && (
        <>
          <p className={styles.message} role="alert">
            {formError}
          </p>
          <div className={styles.retryLink}>
            <TextLink href={forgotPasswordHref}>Запросить новую ссылку</TextLink>
          </div>
        </>
      )}
    </AuthLayout>
  );
}
