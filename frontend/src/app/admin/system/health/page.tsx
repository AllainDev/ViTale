'use client';

import HealthBoard from '@/components/admin/system/HealthBoard';

export default function SystemHealthPage() {
  return (
    <div className="space-y-4">
      <h1 className="text-2xl font-bold text-muc">Sức khoẻ hệ thống</h1>
      <HealthBoard />
    </div>
  );
}
