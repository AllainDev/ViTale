'use client';

import { useEffect, Suspense } from 'react';
import Link from 'next/link';
import { useRouter, useSearchParams } from 'next/navigation';
import { useAuth } from '../../../context/AuthContext';
import { Loader2 } from 'lucide-react';
import { useLanguage } from '../../../context/LanguageContext';
import { tr } from '../../../lib/i18n';
import { hasPendingClaim } from '../../../lib/pendingClaim';
import { pathFor } from '../../../lib/routes';

function CallbackContent() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const { refreshProfile } = useAuth();
  const { language } = useLanguage();
  const t = tr(language);

  const error = searchParams.get('error');
  const status = searchParams.get('status');

  useEffect(() => {
    // V4-02: có lỗi ⇒ ở lại trang này hiện thông báo (không tự chuyển về trang chủ).
    if (error) return;

    // C-2: The backend no longer sends ?token= in the URL.
    // Instead it sets an HttpOnly cookie and redirects with ?status=success.
    // We just need to refresh the profile to hydrate the auth context.
    if (status === 'success') {
      // V11: khách quét QR trước khi đăng nhập ⇒ quay lại /scan để tự mở khoá.
      refreshProfile().then(() => router.push(hasPendingClaim() ? '/scan?resume=1' : '/'));
    } else {
      // Fallback for any unexpected state
      router.push('/');
    }
  }, [error, status, router, refreshProfile]);

  if (error) {
    const messages: Record<string, string> = t.authMsg.oauthErrors;
    return (
      <div role="alert" className="flex h-screen w-full flex-col items-center justify-center gap-4 bg-stone-50 px-6 text-center text-stone-700">
        <p className="text-base font-semibold">{t.authMsg.loginFailedTitle}</p>
        <p className="max-w-md text-sm">{messages[error] ?? t.authMsg.oauthErrors.generic}</p>
        <Link
          href={pathFor(language === 'vi' ? 'vi' : 'en', 'auth')}
          className="rounded-full bg-orange-500 px-5 py-2 text-sm font-medium text-white hover:bg-orange-600"
        >
          {t.authMsg.backToLogin}
        </Link>
      </div>
    );
  }

  return (
    <div className="flex h-screen w-full flex-col items-center justify-center gap-4 text-stone-600 bg-stone-50">
      <Loader2 className="h-8 w-8 animate-spin text-orange-500" />
      <p className="text-sm font-medium">{t.authMsg.completingLogin}</p>
    </div>
  );
}

export default function AuthCallbackPage() {
  return (
    <Suspense fallback={<div className="flex h-screen w-full items-center justify-center bg-stone-50"><Loader2 className="h-8 w-8 animate-spin text-orange-500" /></div>}>
      <CallbackContent />
    </Suspense>
  );
}
