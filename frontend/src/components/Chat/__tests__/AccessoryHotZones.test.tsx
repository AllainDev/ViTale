import { render, screen, fireEvent, within } from '@testing-library/react';
import '@testing-library/jest-dom';
import { AccessoryHotZones } from '../AccessoryHotZones';

const TAP_KEYS = ['hat', 'ao', 'dayDeoEo'] as const;

describe('AccessoryHotZones', () => {
  it('renders 3 zones by default (hat / ao / dayDeoEo)', () => {
    const onTap = jest.fn();
    render(<AccessoryHotZones language="vi" onTap={onTap} />);

    const wrapper = screen.getByTestId('accessory-hot-zones');
    expect(wrapper).toBeInTheDocument();

    TAP_KEYS.forEach((key) => {
      const zone = within(wrapper).getByTestId(`accessory-zone-${key}`);
      expect(zone).toBeTruthy();
      expect(zone).toHaveAttribute('data-accessory', key);
    });
  });

  it('renders nothing when enabled=false', () => {
    const onTap = jest.fn();
    const { container } = render(
      <AccessoryHotZones language="vi" onTap={onTap} enabled={false} />,
    );
    expect(screen.queryByTestId('accessory-hot-zones')).not.toBeInTheDocument();
    expect(container.firstChild).toBeNull();
  });

  it('calls onTap with the correct key when a zone is clicked', () => {
    const onTap = jest.fn();
    render(<AccessoryHotZones language="vi" onTap={onTap} />);

    const hatZone = document.querySelector('[data-accessory="hat"]') as HTMLElement;
    fireEvent.click(hatZone);

    expect(onTap).toHaveBeenCalledTimes(1);
    expect(onTap).toHaveBeenCalledWith('hat');
  });

  it('uses Vietnamese label in aria-label by default', () => {
    const onTap = jest.fn();
    render(<AccessoryHotZones language="vi" onTap={onTap} />);

    const hatZone = document.querySelector('[data-accessory="hat"]') as HTMLElement;
    expect(hatZone).toHaveAttribute('aria-label', 'Nón lá');

    const aoZone = document.querySelector('[data-accessory="ao"]') as HTMLElement;
    expect(aoZone).toHaveAttribute('aria-label', 'Áo dài');

    const beltZone = document.querySelector('[data-accessory="dayDeoEo"]') as HTMLElement;
    expect(beltZone).toHaveAttribute('aria-label', 'Dây đeo eo');
  });

  it('switches aria-label to English when language=en', () => {
    const onTap = jest.fn();
    render(<AccessoryHotZones language="en" onTap={onTap} />);

    const hatZone = document.querySelector('[data-accessory="hat"]') as HTMLElement;
    expect(hatZone).toHaveAttribute('aria-label', 'Conical hat');

    const beltZone = document.querySelector('[data-accessory="dayDeoEo"]') as HTMLElement;
    expect(beltZone).toHaveAttribute('aria-label', 'Waist sash');
  });

  // V-32.9d: positions were repositioned to land ON the actual accessories.
  it('positions zones at top%/left% relative to the wrapper (V-32.9d)', () => {
    const onTap = jest.fn();
    const { container } = render(<AccessoryHotZones language="vi" onTap={onTap} />);

    const hatZone = container.querySelector('[data-accessory="hat"]') as HTMLElement;
    expect(hatZone.style.top).toMatch(/^18%/);
    expect(hatZone.style.left).toMatch(/^50%/);

    const aoZone = container.querySelector('[data-accessory="ao"]') as HTMLElement;
    expect(aoZone.style.top).toMatch(/^52%/);
    expect(aoZone.style.left).toMatch(/^50%/);

    const beltZone = container.querySelector('[data-accessory="dayDeoEo"]') as HTMLElement;
    expect(beltZone.style.top).toMatch(/^66%/);
    expect(beltZone.style.left).toMatch(/^50%/);
  });

  it('dispatches ao tap separately from hat tap', () => {
    const onTap = jest.fn();
    render(<AccessoryHotZones language="vi" onTap={onTap} />);

    fireEvent.click(document.querySelector('[data-accessory="ao"]') as HTMLElement);
    expect(onTap).toHaveBeenCalledWith('ao');
    expect(onTap).toHaveBeenCalledTimes(1);

    fireEvent.click(document.querySelector('[data-accessory="dayDeoEo"]') as HTMLElement);
    expect(onTap).toHaveBeenCalledTimes(2);
    expect(onTap).toHaveBeenLastCalledWith('dayDeoEo');
  });

  // ── V-32.9b + V-32.9d ────────────────────────────────────────────────
  // Dot visual is via CSS ::after pseudo-element; we test the data-hint-active
  // data-attribute that drives the breathing animation class.
  it('sets data-hint-active=false on every zone by default (no pulse animation)', () => {
    const onTap = jest.fn();
    const { container } = render(<AccessoryHotZones language="vi" onTap={onTap} />);
    const wrapper = container.querySelector('[data-testid="accessory-hot-zones"]') as HTMLElement;
    expect(wrapper).toHaveAttribute('data-hint-active', 'false');
    TAP_KEYS.forEach((key) => {
      const zone = container.querySelector(`[data-accessory="${key}"]`) as HTMLElement;
      expect(zone).toHaveAttribute('data-hint-active', 'false');
    });
  });

  it('sets data-hint-active=true on every zone when showHints=true (breathe animation)', () => {
    const onTap = jest.fn();
    const { container } = render(
      <AccessoryHotZones language="vi" onTap={onTap} showHints />,
    );
    const wrapper = container.querySelector('[data-testid="accessory-hot-zones"]') as HTMLElement;
    expect(wrapper).toHaveAttribute('data-hint-active', 'true');
    TAP_KEYS.forEach((key) => {
      const zone = container.querySelector(`[data-accessory="${key}"]`) as HTMLElement;
      expect(zone).toHaveAttribute('data-hint-active', 'true');
    });
  });

  it('flips data-hint-active back to false when showHints is unset', () => {
    const onTap = jest.fn();
    const { container, rerender } = render(
      <AccessoryHotZones language="vi" onTap={onTap} showHints />,
    );
    let wrapper = container.querySelector('[data-testid="accessory-hot-zones"]') as HTMLElement;
    expect(wrapper).toHaveAttribute('data-hint-active', 'true');

    rerender(<AccessoryHotZones language="vi" onTap={onTap} showHints={false} />);
    wrapper = container.querySelector('[data-testid="accessory-hot-zones"]') as HTMLElement;
    expect(wrapper).toHaveAttribute('data-hint-active', 'false');
  });

  it('marks zone as data-tapped=true for 320ms after click (ripple feedback)', () => {
    const onTap = jest.fn();
    const { container } = render(<AccessoryHotZones language="vi" onTap={onTap} />);

    const hatZone = container.querySelector('[data-accessory="hat"]') as HTMLElement;
    fireEvent.click(hatZone);
    expect(hatZone).toHaveAttribute('data-tapped', 'true');

    // Sau 320ms timer, flip back to false (the component sets this via setTimeout).
  });
});
