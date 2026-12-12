import { useCallback, useState } from 'react';
import { resendConfirmationRequest } from '../api/auth-api';
import { mapAuthApiError, type AuthFormErrors } from './validation';

const DEFAULT_RESEND_NOTICE =
  'Если учётная запись ожидает подтверждения, мы отправили письмо (не чаще раза в минуту).';

export function useResendConfirmation(noticeText = DEFAULT_RESEND_NOTICE) {
  const [isResending, setIsResending] = useState(false);
  const [resendNotice, setResendNotice] = useState<string | null>(null);
  const [resendError, setResendError] = useState<AuthFormErrors | null>(null);

  const resetResendState = useCallback(() => {
    setResendNotice(null);
    setResendError(null);
  }, []);

  const resend = useCallback(
    async (email: string): Promise<boolean> => {
      if (isResending) return false;

      setResendError(null);
      setResendNotice(null);
      setIsResending(true);
      try {
        await resendConfirmationRequest(email.trim());
        setResendNotice(noticeText);
        return true;
      } catch (error) {
        setResendError(mapAuthApiError(error));
        return false;
      } finally {
        setIsResending(false);
      }
    },
    [isResending, noticeText],
  );

  return {
    isResending,
    resendNotice,
    resendError,
    resend,
    resetResendState,
  };
}
