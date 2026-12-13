import { useRef, useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router';
import {
  mapAuthApiError,
  removeFieldError,
  useAuth,
  useResendConfirmation,
  validateRegisterInput,
  type AuthFieldName,
  type AuthFormErrors,
} from '@/features/auth';
import { Button } from '@/shared/ui/button/Button';
import { Checkbox } from '@/shared/ui/checkbox/Checkbox';
import { Icon } from '@/shared/ui/icon/Icon';
import { TextField } from '@/shared/ui/text-field/TextField';
import { TextLink } from '@/shared/ui/text-link/TextLink';
import { AuthLayout } from '@/widgets/auth-layout';
import styles from './RegistrationPage.module.css';

export function RegistrationPage({
  loginHref,
  successHref,
}: {
  loginHref: string;
  successHref: string;
}) {
  const { register } = useAuth();
  const agreement = useRef<HTMLDialogElement>(null);
  const privacy = useRef<HTMLDialogElement>(null);
  const navigate = useNavigate();
  const [errors, setErrors] = useState<AuthFormErrors>({});
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [pendingEmail, setPendingEmail] = useState<string | null>(null);
  const { isResending, resendNotice, resendError, resend, resetResendState } =
    useResendConfirmation();

  function clearFieldError(field: AuthFieldName) {
    setErrors((prev) => removeFieldError(prev, field));
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (isSubmitting) return;

    const formData = new FormData(event.currentTarget);
    const name = String(formData.get('name') ?? '');
    const email = String(formData.get('email') ?? '');
    const password = String(formData.get('password') ?? '');
    const passwordConfirmation = String(formData.get('passwordConfirmation') ?? '');
    const consent = formData.get('consent') === 'on';

    const validationErrors = validateRegisterInput({
      name,
      email,
      password,
      passwordConfirmation,
      consent,
    });
    if (validationErrors) {
      setErrors(validationErrors);
      return;
    }

    setErrors({});
    setIsSubmitting(true);
    try {
      const result = await register({ name, email, password });
      if (result.autoLoggedIn) {
        navigate(successHref, { replace: true });
      } else {
        setPendingEmail(email.trim());
        resetResendState();
      }
    } catch (error) {
      setErrors(mapAuthApiError(error));
    } finally {
      setIsSubmitting(false);
    }
  }

  async function handleResend(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!pendingEmail) return;
    setErrors({});
    await resend(pendingEmail);
  }

  if (pendingEmail) {
    const displayedError = resendError?.form ?? errors.form;
    return (
      <AuthLayout
        title="Подтвердите почту"
        onSubmit={handleResend}
        fields={
          <p className={styles.notice} role="status">
            Мы отправили письмо со ссылкой для подтверждения на{' '}
            <strong>{pendingEmail}</strong>. Перейдите по ссылке из письма, чтобы
            активировать вход.
          </p>
        }
        footer={
          <>
            <span>Уже подтвердили почту?</span>
            <TextLink href={loginHref}>Войти</TextLink>
          </>
        }
      >
        <Button type="submit" fullWidth disabled={isResending}>
          {isResending ? 'Отправка…' : 'Отправить письмо повторно'}
        </Button>
        {displayedError && (
          <p className={styles.message} role="alert">
            {displayedError}
          </p>
        )}
        {!displayedError && resendNotice && (
          <p className={styles.notice} role="status">
            {resendNotice}
          </p>
        )}
      </AuthLayout>
    );
  }

  return (
    <AuthLayout
      title="Создание аккаунта"
      onSubmit={handleSubmit}
      fields={
        <>
          <TextField
            label="Имя и фамилия"
            placeholder="Например, Анна Иванова"
            name="name"
            autoComplete="name"
            leadingIcon={<Icon name="user" />}
            disabled={isSubmitting}
            error={errors.fields?.name}
            onChange={() => clearFieldError('name')}
            required
          />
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
          <TextField
            label="Пароль"
            placeholder="Минимум 12 символов"
            name="password"
            type="password"
            autoComplete="new-password"
            leadingIcon={<Icon name="lock" />}
            disabled={isSubmitting}
            error={errors.fields?.password}
            onChange={() => {
              clearFieldError('password');
              clearFieldError('passwordConfirmation');
            }}
            passwordToggle
            required
          />
          <TextField
            label="Повторите пароль"
            placeholder="Повторите пароль"
            name="passwordConfirmation"
            type="password"
            autoComplete="new-password"
            leadingIcon={<Icon name="lock" />}
            disabled={isSubmitting}
            error={errors.fields?.passwordConfirmation}
            onChange={() => clearFieldError('passwordConfirmation')}
            passwordToggle
            required
          />
        </>
      }
      footer={
        <>
          <span>Уже есть аккаунт?</span>
          <TextLink href={loginHref}>Войти</TextLink>
        </>
      }
    >
      <div className={styles.consent}>
        <Checkbox name="consent" aria-labelledby="consent-label" disabled={isSubmitting}
          onChange={() => clearFieldError('consent')} required />
        <span id="consent-label">
          Я принимаю <button type="button" onClick={() => agreement.current?.showModal()}>пользовательское соглашение</button>
          {' '}и <button type="button" onClick={() => privacy.current?.showModal()}>политику конфиденциальности</button>
        </span>
      </div>
      <dialog ref={agreement} className={styles.document} aria-labelledby="agreement-heading">
        <h2 id="agreement-heading">Пользовательское соглашение</h2>
        <p>Демонстрационная версия Metron предназначена для работы с синтетическими кадровыми данными.</p>
        <p>Используйте собственную учётную запись. Не вводите в чат персональные данные сотрудников,
          пароли или конфиденциальные сведения. Перед принятием решений проверяйте расчёты агента.</p>
        <Button size="compact" onClick={() => agreement.current?.close()}>Закрыть</Button>
      </dialog>
      <dialog ref={privacy} className={styles.document} aria-labelledby="privacy-heading">
        <h2 id="privacy-heading">Политика конфиденциальности</h2>
        <p>В демоверсии имя и адрес почты используются для работы с учётной записью.
          Вопросы, ответы и отчёты сохраняются на сервере. Запрос и контекст диалога могут
          передаваться поставщику языковой модели.</p>
        <p>Архив скрывает чат из активных диалогов. При удалении чата сохранённые отчёты
          остаются доступны. Управлять ссылками на них можно из самого отчёта.</p>
        <Button size="compact" onClick={() => privacy.current?.close()}>Закрыть</Button>
      </dialog>
      {errors.fields?.consent && (
        <p className={styles.message} role="alert">
          {errors.fields.consent}
        </p>
      )}
      <Button type="submit" fullWidth disabled={isSubmitting}>
        {isSubmitting ? 'Создание аккаунта…' : 'Создать аккаунт'}
      </Button>
      {errors.form && (
        <p className={styles.message} role="alert">
          {errors.form}
        </p>
      )}
    </AuthLayout>
  );
}
