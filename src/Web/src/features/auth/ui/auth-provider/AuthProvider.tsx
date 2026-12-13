import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import { getCurrentUser, updateCurrentUserName, type User } from '@/entities/user';
import { ApiError } from '@/shared/api';
import {
  loginRequest,
  logoutRequest,
  refreshSessionRequest,
  registerRequest,
  type LoginPayload,
  type RegisterPayload,
  type TokenResult,
} from '../../api/auth-api';
import { AuthContext, type AuthContextValue, type AuthStatus } from '../../model/auth-context';

const REFRESH_BUFFER_MS = 30_000;
const MIN_REFRESH_DELAY_MS = 5_000;

type SessionToken = {
  value: string;
  expiresAt: number;
};

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<AuthStatus>('loading');
  const [user, setUser] = useState<User | null>(null);
  const statusRef = useRef<AuthStatus>('loading');
  const tokenRef = useRef<SessionToken | null>(null);
  const refreshTimerRef = useRef<number | null>(null);
  const sessionEpochRef = useRef(0);

  const updateStatus = useCallback((next: AuthStatus) => {
    statusRef.current = next;
    setStatus(next);
  }, []);

  const clearRefreshTimer = useCallback(() => {
    if (refreshTimerRef.current !== null) {
      window.clearTimeout(refreshTimerRef.current);
      refreshTimerRef.current = null;
    }
  }, []);

  const clearSession = useCallback((explicit = false) => {
    sessionEpochRef.current += 1;
    clearRefreshTimer();
    tokenRef.current = null;
    setUser(null);
    updateStatus(explicit ? 'signed-out' : 'unauthenticated');
  }, [clearRefreshTimer, updateStatus]);

  const scheduleRefresh = useCallback(
    (expiresInSeconds: number, epoch: number) => {
      clearRefreshTimer();
      const delayMs = Math.max(
        expiresInSeconds * 1000 - REFRESH_BUFFER_MS,
        MIN_REFRESH_DELAY_MS,
      );
      refreshTimerRef.current = window.setTimeout(async () => {
        try {
          const next = await refreshSessionRequest();
          if (epoch !== sessionEpochRef.current) {
            return;
          }
          tokenRef.current = {
            value: next.accessToken,
            expiresAt: Date.now() + next.expiresIn * 1000,
          };
          scheduleRefresh(next.expiresIn, epoch);
          try {
            const currentUser = await getCurrentUser(next.accessToken);
            if (epoch === sessionEpochRef.current) {
              setUser(currentUser);
            }
          } catch (err) {
            if (err instanceof ApiError && (err.status === 401 || err.status === 403)
              && epoch === sessionEpochRef.current) {
              clearSession();
            }
          }
        } catch {
          if (epoch === sessionEpochRef.current) {
            clearSession();
          }
        }
      }, delayMs);
    },
    [clearRefreshTimer, clearSession],
  );

  const applyTokens = useCallback(
    (tokens: TokenResult, epoch: number) => {
      tokenRef.current = {
        value: tokens.accessToken,
        expiresAt: Date.now() + tokens.expiresIn * 1000,
      };
      scheduleRefresh(tokens.expiresIn, epoch);
      return tokens.accessToken;
    },
    [scheduleRefresh],
  );

  useEffect(() => {
    let cancelled = false;
    const epoch = sessionEpochRef.current;

    async function restoreSession() {
      try {
        const tokens = await refreshSessionRequest();
        if (cancelled || epoch !== sessionEpochRef.current) return;
        const currentUser = await getCurrentUser(tokens.accessToken);
        if (cancelled || epoch !== sessionEpochRef.current) return;
        applyTokens(tokens, epoch);
        setUser(currentUser);
        updateStatus('authenticated');
      } catch {
        if (!cancelled && epoch === sessionEpochRef.current) {
          clearSession();
        }
      }
    }

    void restoreSession();

    return () => {
      cancelled = true;
      clearRefreshTimer();
    };
  }, [applyTokens, clearRefreshTimer, clearSession, updateStatus]);

  const getAccessToken = useCallback(async (): Promise<string | null> => {
    const current = tokenRef.current;
    if (current && current.expiresAt - Date.now() > REFRESH_BUFFER_MS) {
      return current.value;
    }

    if ((statusRef.current === 'unauthenticated' || statusRef.current === 'signed-out') && !current) {
      return null;
    }

    const epoch = sessionEpochRef.current;
    try {
      const next = await refreshSessionRequest();
      if (epoch !== sessionEpochRef.current) {
        return null;
      }
      const token = applyTokens(next, epoch);
      try {
        const currentUser = await getCurrentUser(next.accessToken);
        if (epoch === sessionEpochRef.current) {
          setUser(currentUser);
        }
      } catch (err) {
        if (err instanceof ApiError && (err.status === 401 || err.status === 403)
          && epoch === sessionEpochRef.current) {
          clearSession();
          return null;
        }
      }
      return token;
    } catch {
      if (epoch === sessionEpochRef.current) {
        clearSession();
      }
      return null;
    }
  }, [applyTokens, clearSession]);

  const login = useCallback(
    async (payload: LoginPayload) => {
      sessionEpochRef.current += 1;
      const epoch = sessionEpochRef.current;

      const tokens = await loginRequest({
        email: payload.email.trim(),
        password: payload.password,
      });
      if (epoch !== sessionEpochRef.current) {
        return;
      }

      try {
        const currentUser = await getCurrentUser(tokens.accessToken);
        if (epoch !== sessionEpochRef.current) {
          return;
        }
        applyTokens(tokens, epoch);
        setUser(currentUser);
        updateStatus('authenticated');
      } catch (error) {
        if (epoch === sessionEpochRef.current) {
          clearSession();
        }
        throw error;
      }
    },
    [applyTokens, clearSession, updateStatus],
  );

  const changeName = useCallback(async (name: string) => {
    const epoch = sessionEpochRef.current;
    const token = await getAccessToken();
    if (!token || epoch !== sessionEpochRef.current) {
      throw new Error('Сессия истекла.');
    }

    const updatedUser = await updateCurrentUserName(name, token);
    if (epoch === sessionEpochRef.current) {
      setUser(updatedUser);
    }
  }, [getAccessToken]);

  const register = useCallback(
    async (payload: RegisterPayload): Promise<{ autoLoggedIn: boolean }> => {
      const normalizedEmail = payload.email.trim();
      await registerRequest({
        email: normalizedEmail,
        password: payload.password,
        name: payload.name.trim(),
      });

      return { autoLoggedIn: false };
    },
    [],
  );

  const logout = useCallback(async () => {
    clearSession(true);
    try {
      await logoutRequest();
    } catch {
      // Local session is already cleared; ignore network/logout errors.
    }
  }, [clearSession]);

  const value = useMemo<AuthContextValue>(
    () => ({
      status,
      user,
      getAccessToken,
      changeName,
      login,
      register,
      logout,
    }),
    [status, user, getAccessToken, changeName, login, register, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
