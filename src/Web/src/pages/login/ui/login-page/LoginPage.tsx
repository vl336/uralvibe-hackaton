import { useState } from 'react';
import { Button } from '@/shared/ui/button/Button';
import { Icon } from '@/shared/ui/icon/Icon';
import { TextField } from '@/shared/ui/text-field/TextField';
import { TextLink } from '@/shared/ui/text-link/TextLink';
import { AuthLayout } from '@/widgets/auth-layout';

export function LoginPage({ registrationHref }: { registrationHref: string }) {
  const [submitted, setSubmitted] = useState(false);

  return (
    <AuthLayout
      title="Вход в аккаунт"
      onSubmit={(event) => {
        event.preventDefault();
        setSubmitted(true);
      }}
      fields={
        <>
          <TextField
            label="Рабочая почта"
            placeholder="name@company.ru"
            name="email"
            type="email"
            autoComplete="username"
            leadingIcon={<Icon name="mail" />}
            required
          />
          <TextField
            label="Пароль"
            placeholder="Введите пароль"
            name="password"
            type="password"
            autoComplete="current-password"
            leadingIcon={<Icon name="lock" />}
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
      <Button type="submit" fullWidth>Войти</Button>
      {submitted && <output>Вход станет доступен после подключения сервера авторизации.</output>}
    </AuthLayout>
  );
}
