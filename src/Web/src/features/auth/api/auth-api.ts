import { z } from 'zod';
import { requestJson, requestVoid } from '@/shared/api';

const registerResponseSchema = z.object({
  userId: z.string().min(1),
});

const tokenResponseSchema = z.object({
  accessToken: z.string().min(1),
  expiresIn: z.number().int().positive(),
});

export type RegisterPayload = {
  email: string;
  password: string;
  name: string;
};

export type LoginPayload = {
  email: string;
  password: string;
};

export type TokenResult = z.infer<typeof tokenResponseSchema>;

let inflightRefresh: Promise<TokenResult> | null = null;

export async function registerRequest(
  payload: RegisterPayload,
  signal?: AbortSignal,
): Promise<{ userId: string }> {
  return requestJson('/api/auth/register', {
    method: 'POST',
    body: payload,
    signal,
    schema: registerResponseSchema,
  });
}

export async function loginRequest(
  payload: LoginPayload,
  signal?: AbortSignal,
): Promise<TokenResult> {
  return requestJson('/api/auth/login', {
    method: 'POST',
    body: payload,
    signal,
    schema: tokenResponseSchema,
  });
}

export function refreshSessionRequest(): Promise<TokenResult> {
  if (!inflightRefresh) {
    inflightRefresh = requestJson('/api/auth/refresh', {
      method: 'POST',
      schema: tokenResponseSchema,
    }).finally(() => {
      inflightRefresh = null;
    });
  }
  return inflightRefresh;
}

export async function logoutRequest(): Promise<void> {
  await requestVoid('/api/auth/logout', {
    method: 'POST',
  });
}

export async function forgotPasswordRequest(
  email: string,
  signal?: AbortSignal,
): Promise<void> {
  await requestVoid('/api/auth/forgot-password', {
    method: 'POST',
    body: { email },
    signal,
  });
}

export async function resetPasswordRequest(
  payload: { token: string; newPassword: string },
  signal?: AbortSignal,
): Promise<void> {
  await requestVoid('/api/auth/reset-password', {
    method: 'POST',
    body: payload,
    signal,
  });
}

export async function changePasswordRequest(
  payload: { currentPassword: string; newPassword: string },
  accessToken: string,
  signal?: AbortSignal,
): Promise<void> {
  await requestVoid('/api/auth/change-password', {
    method: 'POST',
    body: payload,
    accessToken,
    signal,
  });
}

export async function confirmEmailRequest(
  token: string,
  signal?: AbortSignal,
): Promise<void> {
  await requestVoid('/api/auth/confirm-email', {
    method: 'POST',
    body: { token },
    signal,
  });
}

export async function resendConfirmationRequest(
  email: string,
  signal?: AbortSignal,
): Promise<void> {
  await requestVoid('/api/auth/resend-confirmation', {
    method: 'POST',
    body: { email },
    signal,
  });
}
