import { fireEvent, render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import { PassportMap } from '../PassportMap';
import { tr, type Translations } from '../../../lib/i18n';

beforeAll(() => {
  global.ResizeObserver = class { observe() {} unobserve() {} disconnect() {} } as unknown as typeof ResizeObserver;
});

const t = tr('vi').journey.map as Translations['journey']['map'];

it('34 tỉnh có tên, không vẽ ghim; tỉnh có điểm bấm được, tỉnh khác không', () => {
  const onOpen = jest.fn();
  const { container } = render(
    <PassportMap
      language="vi"
      t={t}
      onOpen={onOpen}
      provinces={[{ provinceCode: 'HN', name: 'HN', destinationCount: 1, coverThumbUrl: null,
        pins: [{ id: 'a', name: 'Hồ Gươm', latitude: 21.03, longitude: 105.85, visited: true }] }]}
    />,
  );
  expect(container.querySelectorAll('[data-province]')).toHaveLength(34);
  expect(screen.getByText('Hà Nội')).toBeInTheDocument();
  expect(screen.queryByText('Hồ Gươm')).not.toBeInTheDocument();

  fireEvent.click(container.querySelector('[data-province="HN"]')!);
  expect(onOpen).toHaveBeenCalledWith('HN');
  fireEvent.click(container.querySelector('[data-province="HUE"]')!);
  expect(onOpen).toHaveBeenCalledTimes(1);
});
