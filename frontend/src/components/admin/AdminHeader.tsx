'use client';

import { UserCircle, Clock } from 'lucide-react';
import { useStaff } from '@/context/StaffContext';

function formatTime(iso: string): string {
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return '';
  return d.toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit', hour12: false });
}

export default function AdminHeader() {
  const { me } = useStaff();
  const expiresAt = me?.sessionExpiresAt ? formatTime(me.sessionExpiresAt) : '';

  return (
    <header className="h-14 bg-white border-b border-gray-200 flex items-center justify-end px-4 sticky top-0 z-30 shadow-sm">
      <div className="flex items-center gap-4 text-sm text-gray-700">
        {expiresAt && (
          <span className="hidden md:flex items-center gap-1.5 text-gray-500">
            <Clock className="w-4 h-4" aria-hidden="true" />
            Phiên hết hạn lúc {expiresAt}
          </span>
        )}
        <div className="flex items-center gap-2 p-1.5 px-3 rounded-md font-medium select-none">
          <UserCircle className="w-5 h-5 text-gray-400" aria-hidden="true" />
          <span>{me?.displayName ?? ''}</span>
        </div>
      </div>
    </header>
  );
}
