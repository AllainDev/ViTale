/** V3-02: nguồn DUY NHẤT cho nhãn + màu trạng thái mã QR trong admin (API trả 'available' hoặc 'Available'). */
export type QrStatus = 'available' | 'claimed' | 'revoked' | 'expired';

export const QR_STATUSES: QrStatus[] = ['available', 'claimed', 'revoked', 'expired'];

const LABEL: Record<QrStatus, string> = {
  available: 'Còn trống',
  claimed: 'Đã kích hoạt',
  revoked: 'Thu hồi',
  expired: 'Hết hạn',
};

const BADGE: Record<QrStatus, string> = {
  available: 'bg-stone-100 text-stone-700 border-stone-200',
  claimed: 'bg-emerald-50 text-emerald-800 border-emerald-200',
  revoked: 'bg-red-50 text-red-700 border-red-100',
  expired: 'bg-amber-50 text-amber-900 border-amber-200',
};

export function toQrStatus(status: string): QrStatus | null {
  const s = status.toLowerCase();
  return (QR_STATUSES as string[]).includes(s) ? (s as QrStatus) : null;
}

export const isQrRevoked = (status: string) => toQrStatus(status) === 'revoked';

export function qrStatusLabel(status: string): string {
  const s = toQrStatus(status);
  return s ? LABEL[s] : status;
}

export function qrStatusBadgeClass(status: string): string {
  const s = toQrStatus(status);
  return `inline-flex items-center rounded-full border px-2 py-0.5 text-xs font-medium whitespace-nowrap ${s ? BADGE[s] : BADGE.available}`;
}
