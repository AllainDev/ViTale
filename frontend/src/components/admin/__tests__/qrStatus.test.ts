import { QR_STATUSES, qrStatusLabel, toQrStatus } from '../qr/qrStatus';

describe('qrStatus', () => {
  it('map đủ 4 trạng thái sang tiếng Việt, không phân biệt hoa thường', () => {
    expect(QR_STATUSES.map(qrStatusLabel)).toEqual(['Còn trống', 'Đã kích hoạt', 'Thu hồi', 'Hết hạn']);
    expect(qrStatusLabel('Claimed')).toBe('Đã kích hoạt');
    expect(toQrStatus('Expired')).toBe('expired');
  });

  it('trạng thái lạ ⇒ giữ nguyên chuỗi, toQrStatus null', () => {
    expect(toQrStatus('weird')).toBeNull();
    expect(qrStatusLabel('weird')).toBe('weird');
  });
});
