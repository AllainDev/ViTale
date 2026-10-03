import { render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import { GlassCard } from '../GlassCard';
import { NeuInput, NeuTextarea, NeuSelect } from '../NeuInput';

describe('V19 surfaces', () => {
  it('GlassCard render với class glass-card', () => {
    render(<GlassCard data-testid="c">Nội dung</GlassCard>);
    expect(screen.getByTestId('c').className).toContain('glass-card');
    expect(screen.getByTestId('c').className).toContain('rounded-2xl');
  });

  it('GlassCard strong dùng class strong', () => {
    render(<GlassCard strong data-testid="c" />);
    expect(screen.getByTestId('c').className).toContain('glass-card-strong');
  });

  it('NeuInput có neu-input + label', () => {
    render(<NeuInput label="Họ tên" placeholder="Anna" />);
    const input = screen.getByPlaceholderText('Anna');
    expect(input.className).toContain('neu-input');
    expect(screen.getByText('Họ tên')).toBeInTheDocument();
  });

  it('NeuInput error hiển thị thông báo + aria-invalid', () => {
    render(<NeuInput label="Email" error="Sai email" />);
    expect(screen.getByRole('alert').textContent).toBe('Sai email');
    expect(screen.getByLabelText(/Email/).getAttribute('aria-invalid')).toBe('true');
  });

  it('NeuTextarea render + neu-input', () => {
    render(<NeuTextarea label="Ghi chú" placeholder="..." />);
    expect(screen.getByPlaceholderText('...').className).toContain('neu-input');
  });

  it('NeuSelect render với children options', () => {
    render(<NeuSelect label="Loại" defaultValue="a"><option value="a">A</option><option value="b">B</option></NeuSelect>);
    const select = screen.getByLabelText(/Loại/) as HTMLSelectElement;
    expect(select.options.length).toBe(2);
    expect(select.className).toContain('neu-input');
  });
});