import { useEffect, useRef, useState, type FormEvent } from 'react';
import { useLocation, useNavigate, useSearchParams } from 'react-router';
import {
  confirmEmailRequest,
  mapAuthApiError,
  removeFieldError,
  useResendConfirmation,
  validateForgotPasswordInput,
  type AuthFieldName,
  type AuthFormErrors,
} from '@/features/auth';
import { Button } from '@/shared/ui/button/Button';
import { Icon } from '@/shared/ui/icon/Icon';
import { TextField } from '@/shared/ui/text-field/TextField';
import { TextLink } from '@/shared/ui/text-link/TextLink';
import { AuthLayout } from '@/widgets/auth-layout';
import styles from './ConfirmEmailPage.module.css';

type ConfirmationState = 'confirming' | 'confirmed' | 'error';

export function ConfirmEmailPage({ loginHref }: { loginHref: string }) {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const location = useLocation();
  const queryToken = searchParams.get('token')?.trim() ?? '';

  const startedTokenRef = useRef<string | null>(null);
  const isMountedRef = useRef(true);

  const [confirmationState, setConfirmationState] = useState<ConfirmationState>(() =>
    queryToken ? 'confirming' : 'error',
  );
  const [errors, setErrors] = useState<AuthFormErrors>(() =>
    queryToken
      ? {}
      : { form: 'Ссылка для подтверждения почты недействительна или отсутствует.' },
  );
  const { isResending, resendNotice, resendError, resend, resetResendState } =
    useResendConfirmation();

  useEffect(() => {
    isMountedRef.current = true;
    return () => {
      isMountedRef.current = false;
    };
  }, []);

  useEffect(() => {
    if (!queryToken) return;

    const nextParams = new URLSearchParams(searchParams);
    nextParams.delete('token');
    const nextSearch = nextParams.toString();
    navigate(`${location.pathname}${nextSearch ? `?${nextSearch}` : ''}`, { replace: true });

    if (startedTokenRef.current === queryToken) {
      return;
    }
    startedTokenRef.current = queryToken;
    setConfirmationState('confirming');
    setErrors({});

    void (async () => {
      try {
        await confirmEmailRequest(queryToken);
        if (isMountedRef.current) {
          setConfirmationState('confirmed');
          setErrors({});
        }
      } catch (error) {
        if (isMountedRef.current) {
          setConfirmationState('error');
          setErrors(mapAuthApiError(error));
        }
      }
    })();
  }, [location.pathname, navigate, queryToken, searchParams]);

  function clearFieldError(field: AuthFieldName) {
    setErrors((prev) => removeFieldError(prev, field));
    resetResendState();
  }

  async function handleResendSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const formData = new FormData(event.currentTarget);
    const email = String(formData.get('email') ?? '');

    const validationErrors = validateForgotPasswordInput({ email });
    if (validationErrors) {
      setErrors(validationErrors);
      return;
    }

    setErrors({});
    await resend(email);
  }

  function handleConfirmedSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    navigate(loginHref, { replace: true });
  }

  if (confirmationState === 'confirming') {
    return (
      <AuthLayout
        title="Подтверждение почты"
        onSubmit={(event) => event.preventDefault()}
        fields={
          <p className={styles.notice} role="status">
            Подтверждаем почту…
          </p>
        }
        footer={
          <>
            <span>Уже подтвердили?</span>
            <TextLink href={loginHref}>Войти</TextLink>
          </>
        }
      >
        <Button type="button" fullWidth disabled>
          Проверка ссылки…
        </Button>
      </AuthLayout>
    );
  }

  if (confirmationState === 'confirmed') {
    return (
      <AuthLayout
        title="Почта подтверждена"
        onSubmit={handleConfirmedSubmit}
        fields={
          <p className={styles.notice} role="status">
            Ваш адрес почты подтверждён. Теперь вы можете войти в аккаунт.
          </p>
        }
        footer={
          <>
            <span>Готовы начать?</span>
            <TextLink href={loginHref}>Войти</TextLink>
          </>
        }
      >
        <Button type="submit" fullWidth>
          Войти в аккаунт
        </Button>
      </AuthLayout>
    );
  }

  const displayedFormError = resendError?.form ?? errors.form;

  return (
    <AuthLayout
      title="Подтверждение почты"
      onSubmit={handleResendSubmit}
      fields={
        <TextField
          label="Рабочая почта"
          placeholder="name@company.ru"
          name="email"
          type="email"
          autoComplete="email"
          leadingIcon={<Icon name="mail" />}
          disabled={isResending}
          error={errors.fields?.email}
          onChange={() => clearFieldError('email')}
          required
        />
      }
      footer={
        <>
          <span>Уже подтвердили почту?</span>
          <TextLink href={loginHref}>Вернуться ко входу</TextLink>
        </>
      }
    >
      <Button type="submit" fullWidth disabled={isResending}>
        {isResending ? 'Отправка…' : 'Отправить письмо повторно'}
      </Button>
      {displayedFormError && (
        <p className={styles.message} role="alert">
          {displayedFormError}
        </p>
      )}
      {!displayedFormError && resendNotice && (
        <p className={styles.notice} role="status">
          {resendNotice}
        </p>
      )}
    </AuthLayout>
  );
}
