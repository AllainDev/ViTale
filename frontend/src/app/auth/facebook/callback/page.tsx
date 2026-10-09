'use client';
import { useEffect, useState } from 'react';
import { useRouter } from 'next/navigation';
import { authApi } from '../../../../lib/api';
import { useAuth } from '../../../../context/AuthContext';
import { useLanguage } from '../../../../context/LanguageContext';
import { tr } from '../../../../lib/i18n';
import { HatMark } from '../../../../components/site/HatMark';

export default function FacebookCallbackPage() {
  const router = useRouter();
  const { refreshProfile } = useAuth();
  const [status, setStatus] = useState<'loading' | 'error'>('loading');
  const { language } = useLanguage();
  const t = tr(language);
  // Lỗi đã biết lưu dạng mã để hiển thị đúng ngôn ngữ; lỗi từ server giữ nguyên văn.
  const [errorKind, setErrorKind] = useState<'cancelled' | 'failed' | 'verify' | null>(null);
  const [serverMsg, setServerMsg] = useState('');

  useEffect(() => {
    // Facebook implicit flow returns: /callback#access_token=...&expires_in=...
    // We read from window.location.hash (NOT search params — hash is never sent to server)
    const hash = window.location.hash.substring(1); // remove leading '#'
    const params = new URLSearchParams(hash);

    const accessToken = params.get('access_token');
    const error = params.get('error');
    const errorReason = params.get('error_reason');

    if (error || errorReason === 'user_denied' || !accessToken) {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- đọc access_token từ URL hash — chỉ có ở trình duyệt
      setErrorKind(errorReason === 'user_denied' ? 'cancelled' : 'failed');
      setStatus('error');
      return;
    }

    // Send access_token to backend for validation.
    // Server sets the HttpOnly cookie; we refresh profile to hydrate auth context.
    authApi.linkAccount('facebook', accessToken)
      .then(() => refreshProfile())
      .then(() => router.replace('/'))
      .catch((e: unknown) => {
        // V02: KHÔNG lộ err.message gốc từ server. Dùng câu an toàn theo ngôn ngữ.
        setServerMsg(t.errors.generic);
        setErrorKind('verify');
        setStatus('error');
      });
  }, [router, refreshProfile]);

  return (
    <main className="page-wrapper">
      <div className="container" style={{ maxWidth: 400, paddingTop: '8rem', textAlign: 'center' }}>
        {status === 'loading' ? (
          <>
            <HatMark size={72} className="mx-auto mb-6" />
            <h2>{t.authMsg.facebookVerifying}</h2>
            <p style={{ color: 'var(--text-secondary)', marginTop: '0.75rem' }}>{t.authMsg.pleaseWait}</p>
          </>
        ) : (
          <>
            <div style={{ fontSize: '3rem', marginBottom: '1rem' }}>⚠️</div>
            <h2>{t.authMsg.loginFailedTitle}</h2>
            <p style={{ color: 'var(--text-secondary)', margin: '0.75rem 0 1.5rem' }}>
              {serverMsg || (errorKind === 'cancelled' ? t.authMsg.facebookCancelled : errorKind === 'verify' ? t.authMsg.verifyFailed : t.authMsg.facebookFailed)}
            </p>
            <button className="btn btn-outline" onClick={() => router.push('/auth/link')}>
              {t.authMsg.tryAgainLink}
            </button>
          </>
        )}
      </div>
    </main>
  );
}
