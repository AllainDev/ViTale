'use client';

import TrafficDashboard from '@/components/admin/traffic/TrafficDashboard';

/** Traffic (Admin + Manager): lưu lượng, thiết bị, quốc gia, chat theo giờ/ngày VN. RoleGate ở layout admin. */
export default function AdminTrafficPage() {
  return (
    <div className="space-y-4">
      <h1 className="text-2xl font-bold text-muc">Traffic</h1>
      <TrafficDashboard />
    </div>
  );
}
