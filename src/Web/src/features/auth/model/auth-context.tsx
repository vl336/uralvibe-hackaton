import {
  createContext,
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import { getCurrentUser, type User } from '@/entities/user';
import {
  loginRequest,
  logoutRequest,
  refreshSessionRequest,
  registerRequest,
  type LoginPayload,
  type RegisterPayload,
  type TokenResult,
} from '../api/auth-api';

export type AuthStatus = 'loading' | 'authenticated' | 'unauthenticated';

export type AuthContextValue = {
  status: AuthStatus;
  user: User | null;
  getAccessToken: () => Promise<string | null>;
  login: (payload: LoginPayload) => Promise<void>;
  register: (payload: RegisterPayload) => Promise<{ autoLoggedIn: boolean }>;
  logout: () => Promise<void>;
};

export const AuthContext = createContext<AuthContextValue | null>(null);

const REFRESH_BUFFER_MS = 30_000;
const MIN_REFRESH_DELAY_MS = 5_000;

type SessionToken = {
  value: string;
  expiresAt: number;
};

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<AuthStatus>('loading');
  const [user, setUser] = useState<User | null>(null);
  const tokenRef = useRef<SessionToken | null>(null);
  const refreshTimerRef = useRef<number | null>(null);

  const clearRefreshTimer = useCallback(() => {
    if (refreshTimerRef.current !== null) {
      window.clearTimeout(refreshTimerRef.current);
      refreshTimerRef.current = null;
    }
  }, []);

  const clearSession = useCallback(() => {
    clearRefreshTimer();
    tokenRef.current = null;
    setUser(null);
    setStatus('unauthenticated');
  }, [clearRefreshTimer]);

  const scheduleRefresh = useCallback(
    (expiresInSeconds: number) => {
      clearRefreshTimer();
      const delayMs = Math.max(
        expiresInSeconds * 1000 - REFRESH_BUFFER_MS,
        MIN_REFRESH_DELAY_MS,
      );
      refreshTimerRef.current = window.setTimeout(async () => {
        try {
          const next = await refreshSessionRequest();
          tokenRef.current = {
            value: next.accessToken,
            expiresAt: Date.now() + next.expiresIn * 1000,
          };
          scheduleRefresh(next.expiresIn);
        } catch {
          clearSession();
        }
      }, delayMs);
    },
    [clearRefreshTimer, clearSession],
  );

  const applyTokens = useCallback(
    (tokens: TokenResult) => {
      tokenRef.current = {
        value: tokens.accessToken,
        expiresAt: Date.now() + tokens.expiresIn * 1000,
      };
      scheduleRefresh(tokens.expiresIn);
      return tokens.accessToken;
    },
    [scheduleRefresh],
  );

  useEffect(() => {
    let cancelled = false;

    async function restoreSession() {
      try {
        const tokens = await refreshSessionRequest();
        if (cancelled) return;
        const accessToken = applyTokens(tokens);
        const currentUser = await getCurrentUser(accessToken);
        if (cancelled) return;
        setUser(currentUser);
        setStatus('authenticated');
      } catch {
        if (!cancelled) {
          clearSession();
        }
      }
    }

    void restoreSession();

    return () => {
      cancelled = true;
      clearRefreshTimer();
    };
  }, [applyTokens, clearRefreshTimer, clearSession]);

  const getAccessToken = useCallback(async (): Promise<string | null> => {
    const current = tokenRef.current;
    if (current && current.expiresAt - Date.now() > REFRESH_BUFFER_MS) {
      return current.value;
    }

    try {
      const next = await refreshSessionRequest();
      return applyTokens(next);
    } catch {
      clearSession();
      return null;
    }
  }, [applyTokens, clearSession]);

  const login = useCallback(
    async (payload: LoginPayload) => {
      const tokens = await loginRequest({
        email: payload.email.trim(),
        password: payload.password,
      });
      const accessToken = applyTokens(tokens);
      const currentUser = await getCurrentUser(accessToken);
      setUser(currentUser);
      setStatus('authenticated');
    },
    [applyTokens],
  );

  const register = useCallback(
    async (payload: RegisterPayload): Promise<{ autoLoggedIn: boolean }> => {
      const normalizedEmail = payload.email.trim();
      await registerRequest({
        email: normalizedEmail,
        password: payload.password,
        name: payload.name.trim(),
      });

      try {
        await login({ email: normalizedEmail, password: payload.password });
        return { autoLoggedIn: true };
      } catch {
        return { autoLoggedIn: false };
      }
    },
    [login],
  );

  const logout = useCallback(async () => {
    try {
      await logoutRequest();
    } finally {
      clearSession();
    }
  }, [clearSession]);

  const value = useMemo<AuthContextValue>(
    () => ({
      status,
      user,
      getAccessToken,
      login,
      register,
      logout,
    }),
    [status, user, getAccessToken, login, register, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
