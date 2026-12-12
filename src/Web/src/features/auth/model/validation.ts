import { ApiError } from '@/shared/api';

export type AuthFieldName = 'name' | 'email' | 'password' | 'passwordConfirmation' | 'consent';

export type AuthFormErrors = {
  form?: string;
  fields?: Partial<Record<AuthFieldName, string>>;
};

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function removeFieldError(
  prev: AuthFormErrors,
  field: AuthFieldName,
): AuthFormErrors {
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
}

export function validateLoginInput(input: {
  email: string;
  password: string;
}): AuthFormErrors | null {
  const fields: Partial<Record<AuthFieldName, string>> = {};
  const email = input.email.trim();

  if (!email) {
    fields.email = 'Укажите почту.';
  } else if (email.length > 320) {
    fields.email = 'Почта должна содержать не более 320 символов.';
  } else if (!EMAIL_PATTERN.test(email)) {
    fields.email = 'Укажите корректный адрес почты.';
  }

  if (input.password.trim().length === 0) {
    fields.password = 'Укажите пароль.';
  } else if (input.password.length > 128) {
    fields.password = 'Пароль должен содержать не более 128 символов.';
  }

  return Object.keys(fields).length > 0 ? { fields } : null;
}

export function validateRegisterInput(input: {
  name: string;
  email: string;
  password: string;
  passwordConfirmation: string;
  consent: boolean;
}): AuthFormErrors | null {
  const fields: Partial<Record<AuthFieldName, string>> = {};
  const name = input.name.trim();
  const email = input.email.trim();

  if (!name) {
    fields.name = 'Укажите имя.';
  } else if (name.length > 160) {
    fields.name = 'Имя должно содержать не более 160 символов.';
  }

  if (!email) {
    fields.email = 'Укажите почту.';
  } else if (email.length > 320) {
    fields.email = 'Почта должна содержать не более 320 символов.';
  } else if (!EMAIL_PATTERN.test(email)) {
    fields.email = 'Укажите корректный адрес почты.';
  }

  if (input.password.trim().length === 0) {
    fields.password = 'Укажите пароль.';
  } else if (input.password.length < 12 || input.password.length > 128) {
    fields.password = 'Пароль должен содержать от 12 до 128 символов.';
  }

  if (input.password !== input.passwordConfirmation) {
    fields.passwordConfirmation = 'Пароли должны совпадать.';
  }

  if (!input.consent) {
    fields.consent = 'Подтвердите согласие с условиями.';
  }

  return Object.keys(fields).length > 0 ? { fields } : null;
}

export function mapAuthApiError(error: unknown): AuthFormErrors {
  if (error instanceof ApiError) {
    if (error.errors) {
      const fields: Partial<Record<AuthFieldName, string>> = {};
      const extraMessages: string[] = [];

      for (const [rawKey, messages] of Object.entries(error.errors)) {
        const message = messages[0];
        if (!message) continue;

        const key = rawKey.toLowerCase();
        if (key === 'email' || key === 'password' || key === 'name') {
          fields[key] = message;
        } else {
          extraMessages.push(message);
        }
      }

      if (Object.keys(fields).length > 0 || extraMessages.length > 0) {
        return {
          fields: Object.keys(fields).length > 0 ? fields : undefined,
          form: extraMessages[0],
        };
      }
    }

    switch (error.code) {
      case 'INVALID_CREDENTIALS':
        return { form: 'Неверный адрес почты или пароль.' };
      case 'EMAIL_ALREADY_REGISTERED':
        return { fields: { email: 'Учётная запись с таким адресом уже существует.' } };
      case 'AUTH_RATE_LIMITED':
        return { form: 'Слишком много попыток. Подождите немного и попробуйте снова.' };
      case 'ORIGIN_NOT_ALLOWED':
        return { form: 'Запрос отклонён проверкой источника (Origin).' };
      case 'ACCESS_DENIED':
        return { form: 'Доступ запрещён.' };
      case 'UNAUTHENTICATED':
      case 'INVALID_REFRESH_SESSION':
        return { form: 'Сессия истекла. Войдите снова.' };
    }

    if (error.status === 403) {
      return { form: 'Доступ запрещён.' };
    }

    if (error.status === 429) {
      return { form: 'Слишком много попыток. Подождите немного и попробуйте снова.' };
    }

    return {
      form: error.detail ?? error.title ?? 'Не удалось выполнить запрос. Попробуйте ещё раз.',
    };
  }

  if (error instanceof TypeError) {
    return { form: 'Не удалось связаться с сервером. Проверьте подключение.' };
  }

  return { form: 'Произошла непредвиденная ошибка. Попробуйте ещё раз.' };
}
