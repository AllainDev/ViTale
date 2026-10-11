import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import '@testing-library/jest-dom';
import { ImportDialog, suggestBatchLabel } from '../qr/ImportDialog';
import { adminQrApi, type QrImportPreviewDto } from '../../../lib/adminQr';

jest.mock('../../../lib/adminQr', () => ({
  adminQrApi: { importPreview: jest.fn(), importCommit: jest.fn() },
}));

jest.mock('html5-qrcode', () => ({
  Html5Qrcode: jest.fn().mockImplementation(() => ({
    scanFile: jest.fn(async (f: File) => {
      if (f.name.startsWith('hong')) throw new Error('no QR');
      return `https://vitale.com.vn/scan#t=VID-${f.name}`;
    }),
    clear: jest.fn(),
  })),
}));

const products = [{ id: 'p1', name: 'Nàng Tấm' }];

function preview(counts: Partial<QrImportPreviewDto['counts']>): QrImportPreviewDto {
  return {
    previewId: 'pv1',
    expiresAt: '2026-10-07T12:00:00Z',
    productId: 'p1',
    productName: 'Nàng Tấm',
    counts: { new: 0, attach: 0, existsSameBatch: 0, conflict: 0, invalidFormat: 0, invalidSignature: 0, duplicateInFile: 0, ...counts },
    rows: [{ line: 3, last6: '8RCE1X', result: 'invalidSignature' }],
    warnings: [],
  };
}

async function toPreview(p: QrImportPreviewDto, fileName = 'danh-sach-ma-lo-01.csv') {
  (adminQrApi.importPreview as jest.Mock).mockResolvedValue(p);
  render(<ImportDialog open products={products} onClose={jest.fn()} onImported={jest.fn()} />);
  fireEvent.change(screen.getByLabelText('Búp bê *'), { target: { value: 'p1' } });
  fireEvent.change(screen.getByLabelText(/File danh sách mã/), {
    target: { files: [new File(['token\n'], fileName, { type: 'text/csv' })] },
  });
  await screen.findByText(/Đã chọn/);
  fireEvent.click(screen.getByRole('button', { name: 'Xem trước' }));
  await screen.findByText('Dòng bị từ chối');
}

describe('ImportDialog', () => {
  beforeEach(() => jest.clearAllMocks());

  it('hiện đúng số theo loại và dòng lỗi', async () => {
    await toPreview(preview({ new: 48, attach: 2, invalidSignature: 1 }));
    expect(screen.getByTestId('count-new')).toHaveTextContent('48');
    expect(screen.getByTestId('count-attach')).toHaveTextContent('2');
    expect(screen.getByTestId('count-invalidSignature')).toHaveTextContent('1');
    expect(screen.getByText('…8RCE1X')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Xác nhận nhập 50 mã' })).toBeEnabled();
  });

  it('gợi ý tên lô khi tên file chứa lo-01', async () => {
    await toPreview(preview({ new: 1 }));
    expect(screen.getByLabelText('Tên lô *')).toHaveValue('Lô 01 — Nàng Tấm');
    expect(suggestBatchLabel('khac.csv')).toBe('');
  });

  it('không có mã hợp lệ ⇒ nút Xác nhận bị khoá', async () => {
    await toPreview(preview({ existsSameBatch: 5, invalidSignature: 1 }));
    expect(screen.getByRole('button', { name: /Xác nhận nhập 0 mã/ })).toBeDisabled();
  });

  it('xác nhận ⇒ gọi commit và báo kết quả', async () => {
    (adminQrApi.importCommit as jest.Mock).mockResolvedValue({ batchId: 'b1', created: 1, attached: 0, skipped: 0 });
    await toPreview(preview({ new: 1 }));
    fireEvent.click(screen.getByRole('button', { name: 'Xác nhận nhập 1 mã' }));
    await waitFor(() => expect(adminQrApi.importCommit).toHaveBeenCalledWith('pv1', 'Lô 01 — Nàng Tấm', undefined));
    expect(await screen.findByText(/Đã nhập 1 mã, gắn 0 mã/)).toBeInTheDocument();
  });

  it('thả ảnh QR ⇒ đọc mã trong ảnh, dựng CSV url_trong_qr gửi xem trước', async () => {
    (adminQrApi.importPreview as jest.Mock).mockResolvedValue(preview({ new: 2 }));
    render(<ImportDialog open products={products} onClose={jest.fn()} onImported={jest.fn()} />);
    fireEvent.change(screen.getByLabelText('Búp bê *'), { target: { value: 'p1' } });
    fireEvent.change(screen.getByLabelText(/File danh sách mã/), {
      target: { files: ['02-B.png', '01-A.png', 'hong.png'].map((n) => new File(['x'], n, { type: 'image/png' })) },
    });
    expect(await screen.findByText('Đọc được 2 mã từ ảnh QR.')).toBeInTheDocument();
    expect(screen.getByText(/Không đọc được: hong.png/)).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Xem trước' }));
    await screen.findByText('Dòng bị từ chối');
    const sent = (adminQrApi.importPreview as jest.Mock).mock.calls[0][1] as File;
    const text = await new Promise<string>((r) => { const fr = new FileReader(); fr.onload = () => r(String(fr.result)); fr.readAsText(sent); });
    expect(text).toBe('url_trong_qr\n"https://vitale.com.vn/scan#t=VID-01-A.png"\n"https://vitale.com.vn/scan#t=VID-02-B.png"');
  });
});
