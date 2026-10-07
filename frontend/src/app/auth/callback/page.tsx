'use client';

import { useEffect, Suspense } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import { useAuth } from '../../../context/AuthContext';
import { Loader2 } from 'lucide-react';
import { useLanguage } from '../../../context/LanguageContext';
import { tr } from '../../../lib/i18n';
import { hasPendingClaim } from '../../../lib/pendingClaim';

function CallbackContent() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const { refreshProfile } = useAuth();
  const { language } = useLanguage();
  const t = tr(language);

  const error = searchParams.get('error');
  const status = searchParams.get('status');

  useEffect(() => {
    if (error) {
      router.push('/');
      return;
    }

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

  return (
    <div className="flex h-screen w-full flex-col items-center justify-center gap-4 text-stone-600 bg-stone-50">
      <Loader2 className="h-8 w-8 animate-spin text-orange-500" />
      <p className="text-sm font-medium">
        {error ? t.authMsg.cancelling : t.authMsg.completingLogin}
      </p>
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
