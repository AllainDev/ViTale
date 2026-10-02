import { fireEvent, render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import { DollSwitcher } from '../DollSwitcher';
import type { OwnedDoll } from '../../../lib/api';

const doll = (id: string, nameEn: string, nameVi: string | null): OwnedDoll => ({
  productId: id, slug: id, nameEn, nameVi, coverImageUrl: null, claimedAt: '2026-10-01T08:00:00Z',
  model: { url: `https://r2.example/${id}.glb`, scale: 2, positionY: -1.2 },
});

const mockSelect = jest.fn().mockResolvedValue(undefined);
let mockDolls: OwnedDoll[] = [];
let mockLanguage = 'vi';

jest.mock('../../../context/ActiveDollContext', () => ({
  useActiveDoll: () => ({ status: 'ready', dolls: mockDolls, active: mockDolls[0] ?? null, select: mockSelect, reload: jest.fn() }),
}));
jest.mock('../../../context/ChatContext', () => ({
  useChat: () => ({ language: mockLanguage, isSpeaking: false, isReasoning: false, isStreaming: false }),
}));

beforeEach(() => {
  mockSelect.mockClear();
  mockLanguage = 'vi';
});

describe('DollSwitcher', () => {
  it('1 búp bê ⇒ bấm không mở listbox, có link mở khoá thêm', () => {
    mockDolls = [doll('id1', 'Tam', 'Nàng Tấm')];
    const onScanMore = jest.fn();
    render(<DollSwitcher onScanMore={onScanMore} />);

    fireEvent.click(screen.getByTestId('doll-switcher'));
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
    expect(screen.getByTestId('doll-switcher')).toHaveTextContent('Nàng Tấm');
    fireEvent.click(screen.getByRole('button', { name: /Mở khoá thêm búp bê/ }));
    expect(onScanMore).toHaveBeenCalled();
  });

  it('2 búp bê ⇒ mở listbox, aria-selected đúng, chọn mục 2 gọi select', () => {
    mockDolls = [doll('id1', 'Tam', 'Nàng Tấm'), doll('id2', 'Tham', 'Cô Thắm')];
    render(<DollSwitcher onScanMore={jest.fn()} />);

    fireEvent.click(screen.getByTestId('doll-switcher'));
    const options = screen.getAllByRole('option');
    expect(screen.getByRole('listbox')).toBeInTheDocument();
    expect(options[0]).toHaveAttribute('aria-selected', 'true');
    expect(options[1]).toHaveAttribute('aria-selected', 'false');
    expect(options[0]).toHaveTextContent('Đang trò chuyện');

    fireEvent.click(options[1]);
    expect(mockSelect).toHaveBeenCalledWith('id2');
  });

  it('bàn phím: ↓ rồi Enter chọn mục 2; Esc đóng và trả focus về nút', () => {
    mockDolls = [doll('id1', 'Tam', 'Nàng Tấm'), doll('id2', 'Tham', 'Cô Thắm')];
    render(<DollSwitcher onScanMore={jest.fn()} />);

    fireEvent.click(screen.getByTestId('doll-switcher'));
    const list = screen.getByRole('listbox');
    fireEvent.keyDown(list, { key: 'ArrowDown' });
    fireEvent.keyDown(list, { key: 'Enter' });
    expect(mockSelect).toHaveBeenCalledWith('id2');

    fireEvent.click(screen.getByTestId('doll-switcher'));
    fireEvent.keyDown(screen.getByRole('listbox'), { key: 'Escape' });
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
    expect(screen.getByTestId('doll-switcher')).toHaveFocus();
  });

  it('nhãn theo ngôn ngữ EN', () => {
    mockLanguage = 'en';
    mockDolls = [doll('id1', 'Tam', 'Nàng Tấm'), doll('id2', 'Tham', 'Cô Thắm')];
    render(<DollSwitcher onScanMore={jest.fn()} />);

    expect(screen.getByTestId('doll-switcher')).toHaveTextContent('Tam');
    fireEvent.click(screen.getByTestId('doll-switcher'));
    expect(screen.getByRole('listbox', { name: 'Choose your doll' })).toBeInTheDocument();
    expect(screen.getAllByRole('option')[0]).toHaveTextContent('Chatting now');
    expect(screen.getByRole('button', { name: /Unlock another doll/ })).toBeInTheDocument();
  });
});
