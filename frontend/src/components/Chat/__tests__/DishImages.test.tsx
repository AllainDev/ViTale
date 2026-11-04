import { render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import { DishGallery, splitDishImages } from '../DishImages';

const LINE =
  '🍽 [![phở](/dishes/pho.webp "Phở — Ảnh: Andy Li, CC0, Wikimedia Commons")](https://commons.wikimedia.org/wiki/File:Pho.jpg) ' +
  '[![bún chả](/dishes/bun-cha.webp "Bún chả — Ảnh: Phương Huy, CC BY-SA 4.0, Wikimedia Commons")](https://commons.wikimedia.org/wiki/File:Bun.jpg)';
const ANSWER = `Ăn **phở** nhé!\n\n📍 Bản đồ: [Phở Thìn](https://maps)\n\n${LINE}`;

describe('splitDishImages', () => {
  it('splits trailing image line into images', () => {
    const { text, images } = splitDishImages(ANSWER);
    expect(text).toBe('Ăn **phở** nhé!\n\n📍 Bản đồ: [Phở Thìn](https://maps)');
    expect(images).toEqual([
      { name: 'phở', src: '/dishes/pho.webp', caption: 'Phở — Ảnh: Andy Li, CC0, Wikimedia Commons', page: 'https://commons.wikimedia.org/wiki/File:Pho.jpg' },
      expect.objectContaining({ name: 'bún chả', src: '/dishes/bun-cha.webp' }),
    ]);
  });

  it('hides a half-typed image line while typing', () => {
    const { text, images } = splitDishImages('Ăn phở nhé!\n\n🍽 [![ph', true);
    expect(text).toBe('Ăn phở nhé!');
    expect(images).toEqual([]);
  });

  it('leaves content without image line unchanged', () => {
    expect(splitDishImages('Chào bạn')).toEqual({ text: 'Chào bạn', images: [] });
  });

  it('ignores images not served from /dishes or not linking to Commons', () => {
    const { images } = splitDishImages('x\n\n🍽 [![a](https://evil.example/a.webp "a — b")](https://commons.wikimedia.org/wiki/File:A.jpg) [![b](/dishes/b.webp "b — c")](https://evil.example)');
    expect(images).toEqual([]);
  });
});

describe('DishGallery', () => {
  it('renders thumbnails linking to Commons; credit only in the link tooltip, not printed under the image', () => {
    render(<DishGallery images={splitDishImages(ANSWER).images} />);
    const img = screen.getByAltText('phở');
    expect(img).toHaveAttribute('src', '/dishes/pho.webp');
    expect(img.closest('a')).toHaveAttribute('href', 'https://commons.wikimedia.org/wiki/File:Pho.jpg');
    expect(img.closest('a')).toHaveAttribute('title', 'Phở — Ảnh: Andy Li, CC0, Wikimedia Commons');
    expect(screen.queryByText(/Ảnh: Andy Li/)).not.toBeInTheDocument();
    expect(screen.getByText('phở')).toBeInTheDocument();
    expect(screen.getByAltText('bún chả')).toBeInTheDocument();
  });

  it('renders nothing without images', () => {
    const { container } = render(<DishGallery images={[]} />);
    expect(container).toBeEmptyDOMElement();
  });
});
