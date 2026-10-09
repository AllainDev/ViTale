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

  it('positions zones at top%/left% relative to the wrapper', () => {
    const onTap = jest.fn();
    const { container } = render(<AccessoryHotZones language="vi" onTap={onTap} />);

    const hatZone = container.querySelector('[data-accessory="hat"]') as HTMLElement;
    expect(hatZone.style.top).toMatch(/^8(%|\s)?$/);
    expect(hatZone.style.left).toMatch(/^50%/);

    const aoZone = container.querySelector('[data-accessory="ao"]') as HTMLElement;
    expect(aoZone.style.top).toMatch(/^42%/);

    const beltZone = container.querySelector('[data-accessory="dayDeoEo"]') as HTMLElement;
    expect(beltZone.style.top).toMatch(/^60%/);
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

  // V-32.9b: hint dot presence tests
  it('does NOT render hint dots by default (showHints=false)', () => {
    const onTap = jest.fn();
    const { container } = render(<AccessoryHotZones language="vi" onTap={onTap} />);
    expect(container.querySelector('.accessory-hint-dot')).toBeNull();
    expect(container.querySelector('[data-testid="accessory-hint-hat"]')).toBeNull();
    expect(container.querySelector('[data-testid="accessory-hint-ao"]')).toBeNull();
    expect(container.querySelector('[data-testid="accessory-hint-dayDeoEo"]')).toBeNull();
  });

  it('renders 3 hint dots when showHints=true', () => {
    const onTap = jest.fn();
    const { container } = render(
      <AccessoryHotZones language="vi" onTap={onTap} showHints />,
    );
    expect(container.querySelector('[data-testid="accessory-hint-hat"]')).toBeTruthy();
    expect(container.querySelector('[data-testid="accessory-hint-ao"]')).toBeTruthy();
    expect(container.querySelector('[data-testid="accessory-hint-dayDeoEo"]')).toBeTruthy();
  });

  it('hint dots have aria-hidden=true (decorative, no SR announcement)', () => {
    const onTap = jest.fn();
    const { container } = render(
      <AccessoryHotZones language="vi" onTap={onTap} showHints />,
    );
    const hint = container.querySelector('[data-testid="accessory-hint-hat"]') as HTMLElement;
    expect(hint).toHaveAttribute('aria-hidden', 'true');
  });

  it('hint dots disappear again when showHints reverts to false', () => {
    const onTap = jest.fn();
    const { container, rerender } = render(
      <AccessoryHotZones language="vi" onTap={onTap} showHints />,
    );
    expect(container.querySelector('.accessory-hint-dot')).toBeTruthy();

    rerender(<AccessoryHotZones language="vi" onTap={onTap} showHints={false} />);
    expect(container.querySelector('.accessory-hint-dot')).toBeNull();
  });
});
