/** V14: nhãn tiếng Việt + tone cho chip trạng thái phiếu. Admin chỉ tiếng Việt (D12). */

export const REQUEST_TYPE_LABEL: Record<string, string> = {
  Order: 'Đặt mua búp bê',
  ProductQuestion: 'Hỏi về sản phẩm',
  AccountSupport: 'Hỗ trợ tài khoản',
  Other: 'Khác',
};

export const REQUEST_STATUS_LABEL: Record<string, string> = {
  New: 'Mới',
  Contacted: 'Đã liên hệ',
  Confirmed: 'Đã xác nhận',
  Paid: 'Đã thanh toán',
  Delivered: 'Đã giao',
  Cancelled: 'Đã huỷ',
  InProgress: 'Đang xử lý',
  Answered: 'Đã trả lời',
  Resolved: 'Đã giải quyết',
  Closed: 'Đã đóng',
};

/** Class tone Tailwind cho chip (theo nhóm). */
export const statusChipClass = (status: string): string => {
  if (status === 'New') return 'bg-hong-sen/15 text-hong-sen ring-hong-sen/30';
  if (status === 'Cancelled') return 'bg-do-son/10 text-do-son ring-do-son/30';
  if (status === 'Delivered' || status === 'Closed' || status === 'Resolved' || status === 'Answered') return 'bg-stone-100 text-stone-600 ring-stone-200';
  return 'bg-amber-100 text-amber-800 ring-amber-200';
};

/** "3 giờ" / "2 ngày" — dùng cho cột Tuổi phiếu. */
export function formatAgeHours(hours: number): string {
  if (hours < 1) return `${Math.max(1, Math.round(hours * 60))} phút`;
  if (hours < 24) return `${Math.round(hours)} giờ`;
  return `${Math.round(hours / 24)} ngày`;
}