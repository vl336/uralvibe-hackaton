import { createContext } from 'react';
import type { User } from '@/entities/user';
import type { LoginPayload, RegisterPayload } from '../api/auth-api';

export type AuthStatus = 'loading' | 'authenticated' | 'unauthenticated' | 'signed-out';

export type AuthContextValue = {
  status: AuthStatus;
  user: User | null;
  getAccessToken: () => Promise<string | null>;
  changeName: (name: string) => Promise<void>;
  login: (payload: LoginPayload) => Promise<void>;
  register: (payload: RegisterPayload) => Promise<{ autoLoggedIn: boolean }>;
  logout: () => Promise<void>;
};

export const AuthContext = createContext<AuthContextValue | null>(null);
