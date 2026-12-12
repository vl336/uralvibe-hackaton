import { useRef, useState } from 'react';
import { Button } from '@/shared/ui/button/Button';
import { Checkbox } from '@/shared/ui/checkbox/Checkbox';
import { Icon } from '@/shared/ui/icon/Icon';
import { TextField } from '@/shared/ui/text-field/TextField';
import { TextLink } from '@/shared/ui/text-link/TextLink';
import { AuthLayout } from '@/widgets/auth-layout';
import styles from './RegistrationPage.module.css';

export function RegistrationPage({ loginHref }: { loginHref: string }) {
  const [submitted, setSubmitted] = useState(false);
  const confirmationRef = useRef<HTMLInputElement>(null);

  function clearPasswordError() {
    confirmationRef.current?.setCustomValidity('');
  }

  return (
    <AuthLayout
      title="Создание аккаунта"
      onSubmit={(event) => {
        event.preventDefault();
        const fields = new FormData(event.currentTarget);
        const confirmation = confirmationRef.current;
        if (!confirmation) {
          return;
        }

        const passwordsMatch = fields.get('password') === confirmation.value;
        confirmation.setCustomValidity(passwordsMatch ? '' : 'Пароли должны совпадать.');
        if (confirmation.reportValidity()) {
          setSubmitted(true);
        }
      }}
      fields={
        <>
          <TextField
            label="Имя и фамилия"
            placeholder="Например, Анна Иванова"
            name="name"
            autoComplete="name"
            leadingIcon={<Icon name="user" />}
            required
          />
          <TextField
            label="Рабочая почта"
            placeholder="name@company.ru"
            name="email"
            type="email"
            autoComplete="email"
            leadingIcon={<Icon name="mail" />}
            required
          />
          <TextField
            label="Пароль"
            placeholder="Введите пароль"
            name="password"
            type="password"
            autoComplete="new-password"
            leadingIcon={<Icon name="lock" />}
            onChange={clearPasswordError}
            passwordToggle
            required
          />
          <TextField
            ref={confirmationRef}
            label="Повторите пароль"
            placeholder="Повторите пароль"
            name="passwordConfirmation"
            type="password"
            autoComplete="new-password"
            leadingIcon={<Icon name="lock" />}
            onChange={clearPasswordError}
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
      <Checkbox className={styles.consent} name="consent" required>
        <span>
          Я принимаю <u>пользовательское соглашение</u>
          <br />
          и <u>политику конфиденциальности</u>
        </span>
      </Checkbox>
      <Button type="submit" fullWidth>Создать аккаунт</Button>
      {submitted && <output>Регистрация станет доступна после подключения сервера авторизации.</output>}
    </AuthLayout>
  );
}
