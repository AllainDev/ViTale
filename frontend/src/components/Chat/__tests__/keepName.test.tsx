import { render } from '@testing-library/react';
import { keepName } from '../keepName';

it('bọc tên Nàng Tấm bằng translate="no" để Google Dịch không đổi tên', () => {
  const { container } = render(<p>{keepName('What can Nàng Tấm do? Ask Tấm!')}</p>);
  const spans = container.querySelectorAll('span[translate="no"]');
  expect(Array.from(spans, (s) => s.textContent)).toEqual(['Nàng Tấm', 'Tấm']);
  expect(container.textContent).toBe('What can Nàng Tấm do? Ask Tấm!');
});
