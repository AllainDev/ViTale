import { render, screen, fireEvent, within } from '@testing-library/react';
import '@testing-library/jest-dom';
import { AccessoryHotZones } from '../AccessoryHotZones';

// V-32.9e: chỉ còn 2 zone (nonBaTam, aoTuThan). dayDeoEo đã drop.
const TAP_KEYS = ['nonBaTam', 'aoTuThan'] as const;

describe('AccessoryHotZones', () => {
  it('renders 2 zones by default (nonBaTam / aoTuThan)', () => {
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

  it('does NOT render a dayDeoEo zone (dropped in V-32.9e)', () => {
    const onTap = jest.fn();
    const { container } = render(<AccessoryHotZones language="vi" onTap={onTap} />);
    expect(container.querySelector('[data-accessory="dayDeoEo"]')).toBeNull();
    expect(container.querySelector('[data-testid="accessory-zone-dayDeoEo"]')).toBeNull();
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

    const hatZone = document.querySelector('[data-accessory="nonBaTam"]') as HTMLElement;
    fireEvent.click(hatZone);

    expect(onTap).toHaveBeenCalledTimes(1);
    expect(onTap).toHaveBeenCalledWith('nonBaTam');
  });

  it('uses Vietnamese label in aria-label by default', () => {
    const onTap = jest.fn();
    render(<AccessoryHotZones language="vi" onTap={onTap} />);

    const hatZone = document.querySelector('[data-accessory="nonBaTam"]') as HTMLElement;
    expect(hatZone).toHaveAttribute('aria-label', 'Nón ba tầm');

    const aoZone = document.querySelector('[data-accessory="aoTuThan"]') as HTMLElement;
    expect(aoZone).toHaveAttribute('aria-label', 'Áo tứ thân');
  });

  it('switches aria-label to English when language=en', () => {
    const onTap = jest.fn();
    render(<AccessoryHotZones language="en" onTap={onTap} />);

    const hatZone = document.querySelector('[data-accessory="nonBaTam"]') as HTMLElement;
    expect(hatZone).toHaveAttribute('aria-label', 'Three-tier hat');

    const aoZone = document.querySelector('[data-accessory="aoTuThan"]') as HTMLElement;
    expect(aoZone).toHaveAttribute('aria-label', 'Four-panel dress');
  });

  // V-32.9e: positions re-tuned for nón ba tầm (top of hat) + áo tứ thân (chest).
  it('positions zones at top%/left% relative to the wrapper (V-32.9e)', () => {
    const onTap = jest.fn();
    const { container } = render(<AccessoryHotZones language="vi" onTap={onTap} />);

    const hatZone = container.querySelector('[data-accessory="nonBaTam"]') as HTMLElement;
    expect(hatZone.style.top).toMatch(/^22%/);
    expect(hatZone.style.left).toMatch(/^50%/);

    const aoZone = container.querySelector('[data-accessory="aoTuThan"]') as HTMLElement;
    expect(aoZone.style.top).toMatch(/^43%/);
    expect(aoZone.style.left).toMatch(/^50%/);
  });

  it('dispatches ao tap separately from nonBaTam tap', () => {
    const onTap = jest.fn();
    render(<AccessoryHotZones language="vi" onTap={onTap} />);

    fireEvent.click(document.querySelector('[data-accessory="aoTuThan"]') as HTMLElement);
    expect(onTap).toHaveBeenCalledWith('aoTuThan');
    expect(onTap).toHaveBeenCalledTimes(1);

    fireEvent.click(document.querySelector('[data-accessory="nonBaTam"]') as HTMLElement);
    expect(onTap).toHaveBeenCalledTimes(2);
    expect(onTap).toHaveBeenLastCalledWith('nonBaTam');
  });

  // ── V-32.9b + V-32.9d hint-active data-attribute wiring ──────────────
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

  it('sets data-hint-active=true on every zone when showHints=true', () => {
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

  it('marks zone as data-tapped=true after click (ripple feedback)', () => {
    const onTap = jest.fn();
    const { container } = render(<AccessoryHotZones language="vi" onTap={onTap} />);

    const hatZone = container.querySelector('[data-accessory="nonBaTam"]') as HTMLElement;
    fireEvent.click(hatZone);
    expect(hatZone).toHaveAttribute('data-tapped', 'true');
  });
});
