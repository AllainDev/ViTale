import type { TokenStatus } from '@/lib/adminDolls';

export type ChipTone = 'green' | 'yellow' | 'red' | 'redSoft' | 'gray' | 'black' | 'blue';

const TONE: Record<ChipTone, string> = {
  green: 'bg-emerald-100 text-emerald-800 border-emerald-200',
  yellow: 'bg-amber-100 text-amber-900 border-amber-200',
  red: 'bg-red-100 text-red-800 border-red-200',
  redSoft: 'bg-red-50 text-red-700 border-red-100',
  gray: 'bg-gray-100 text-gray-700 border-gray-200',
  black: 'bg-gray-900 text-white border-gray-900',
  blue: 'bg-blue-100 text-blue-800 border-blue-200',
};

export default function StatusChip({ tone, children, title }: { tone: ChipTone; children: React.ReactNode; title?: string }) {
  return (
    <span title={title} className={`inline-flex items-center rounded-full border px-2 py-0.5 text-xs font-medium whitespace-nowrap ${TONE[tone]}`}>
      {children}
    </span>
  );
}

export const TOKEN_STATUS_LABEL: Record<TokenStatus, string> = {
  Available: 'Còn trống',
  Claimed: 'Đã kích hoạt',
  Revoked: 'Thu hồi',
  Expired: 'Hết hạn',
};

const TOKEN_STATUS_TONE: Record<TokenStatus, ChipTone> = {
  Available: 'gray',
  Claimed: 'green',
  Revoked: 'redSoft',
  Expired: 'yellow',
};

export function TokenStatusChip({ status }: { status: TokenStatus }) {
  return <StatusChip tone={TOKEN_STATUS_TONE[status]}>{TOKEN_STATUS_LABEL[status]}</StatusChip>;
}

/** Chip trạng thái model của búp bê (dùng ở danh sách + đầu trang chi tiết). */
export function ModelChip({ model }: { model: { hasFile: boolean } | null }) {
  if (!model) return <StatusChip tone="red">Chưa gắn model</StatusChip>;
  return model.hasFile
    ? <StatusChip tone="green">Model sẵn sàng</StatusChip>
    : <StatusChip tone="yellow">Model chưa có file</StatusChip>;
}
