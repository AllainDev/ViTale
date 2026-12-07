import { render, screen, fireEvent } from '@testing-library/react';
import '@testing-library/jest-dom';
import { ThemeProvider } from '../../../context/ThemeContext';
import { ThemeToggle } from '../ThemeToggle';

describe('ThemeToggle', () => {
  beforeEach(() => {
    document.documentElement.classList.remove('dark');
    localStorage.clear();
  });

  it('bật / tắt lớp .dark trên <html> và nhớ lựa chọn', () => {
    render(<ThemeProvider><ThemeToggle lightLabel="Light" darkLabel="Dark" /></ThemeProvider>);
    const btn = screen.getByTestId('theme-toggle');
    expect(btn).toHaveAttribute('aria-pressed', 'false');

    fireEvent.click(btn);
    expect(document.documentElement).toHaveClass('dark');
    expect(localStorage.getItem('vitale_theme')).toBe('dark');
    expect(btn).toHaveAttribute('aria-pressed', 'true');
    expect(btn).toHaveAccessibleName('Light');

    fireEvent.click(btn);
    expect(document.documentElement).not.toHaveClass('dark');
    expect(localStorage.getItem('vitale_theme')).toBe('light');
  });

  it('đọc lớp .dark do script <head> gắn sẵn', () => {
    document.documentElement.classList.add('dark');
    render(<ThemeProvider><ThemeToggle lightLabel="Light" darkLabel="Dark" /></ThemeProvider>);
    expect(screen.getByTestId('theme-toggle')).toHaveAttribute('aria-pressed', 'true');
  });
});
