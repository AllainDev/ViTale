/**
 * Hanoi foods — dữ liệu tham khảo cho Nàng Tấm gợi ý ăn uống.
 *
 * Mỗi món có:
 *   - id, name (vi/en)
 *   - description: 1-2 câu
 *   - origin / history: câu chuyện nguồn gốc
 *   - bestPlaces: 1-3 địa chỉ nổi tiếng
 *   - tips: mẹo ăn / giờ mở / giá
 *
 * Nguồn tham khảo: kinh nghiệm ẩm thực Hà Nội, tổng hợp thêm từ
 *   https://www.tripadvisor.com.vn/Tourism-g293924-Hanoi-Vacations.html
 */

import type { Language, LocalizedText } from './hanoi-stories';

export interface HanoiFood {
  id: string;
  name: LocalizedText;
  description: LocalizedText;
  origin: LocalizedText;
  bestPlaces: string[];
  priceRange: 'rẻ' | 'trung bình' | 'cao' | 'budget' | 'mid' | 'high';
  bestTime: LocalizedText; // thời điểm trong ngày nên ăn
  tips: LocalizedText;
  keywords: string[];
}

export const HANOI_FOODS: HanoiFood[] = [
  {
    id: 'pho-bo',
    name: { vi: 'Phở bò Hà Nội', en: 'Hanoi Beef Pho' },
    description: {
      vi: 'Nước dùng trong vắt từ xương bò ninh kỹ với gừng, hành nướng, quế, hồi; bánh phở tươi; thịt bò chín tái hoặc chín; ăn kèm tương đen, chanh, ớt, rau thơm.',
      en: 'Clear broth simmered long from beef bones with roasted ginger, shallots, cinnamon, star anise; fresh rice noodles; rare or well-done beef; served with dark soy, lime, chili, and fresh herbs.',
    },
    origin: {
      vi: 'Từ làng Vân Cù, Nam Định đầu thế kỷ 20, được gia đình bà Nguyễn Thị Cồ mang lên Hà Nội khoảng 1910-1920. Xem chi tiết trong hanoi-stories.',
      en: 'From Vân Cù village, Nam Dinh, early 20th century. Brought to Hanoi by Mrs. Nguyễn Thị Cồ\'s family around 1910-1920. See hanoi-stories for details.',
    },
    bestPlaces: [
      'Phở Thìn — 13 Lãn Ông, Hoàn Kiếm (gần 40 năm, nổi tiếng)',
      'Phở Bát Đàn — 49 Bát Đàn, Hoàn Kiếm (bát nhỏ, nước thanh)',
      'Phở Gia Truyền — 7 Bát Đàn, Hoàn Kiếm',
      'Phở Thúy — 16 Ngo Hàng Bông, Hoàn Kiếm',
    ],
    priceRange: 'trung bình',
    bestTime: { vi: 'Sáng sớm (6h-9h) — kinh nghiệm ngon nhất', en: 'Early morning (6-9 AM) — peak flavor' },
    tips: {
      vi: 'Ăn nóng. Thêm tương đen + chanh + ớt. Bánh phở tươi thì nước sẽ đục hơn — bình thường. Nếu ăn tại quán lâu đời, cứ gọi "phở tái" là chuẩn nhất.',
      en: 'Eat hot. Add dark soy + lime + chili. Fresh noodles make the broth cloudier — that\'s normal. At long-standing shops, just order "pho tái" (rare beef) for the classic experience.',
    },
    keywords: ['phở', 'pho', 'bò', 'beef', 'noodle', 'soup', 'bát đàn', 'hãng bông', 'lãn ông'],
  },
  {
    id: 'bun-cha',
    name: { vi: 'Bún chả Hà Nội', en: 'Bun Cha Hanoi' },
    description: {
      vi: 'Bún tươi ăn kèm thịt lợn nướng than (viên và miếng) chấm nước mắm pha chua ngọt, đồ chua gồm đu đủ, cà rốt bào sợi; rau sống tổng hợp (xà lách, húng, kinh giới, tía tô).',
      en: 'Fresh vermicelli with charcoal-grilled pork (balls and slices) dipped in sweet-sour fish sauce, pickled papaya-carrot, and a platter of fresh herbs (lettuce, mint, Thai basil, perilla).',
    },
    origin: {
      vi: 'Bún chả trở thành nổi tiếng toàn quốc sau khi Tổng thống Mỹ Obama ăn tại quán Bún Chả Hương Liên năm 2016 — quán này sau đó được đổi tên thành "Bún Chả Obama".',
      en: 'Bun cha became nationally famous after US President Obama ate at Bún Chả Hương Liên in 2016 — the shop was later nicknamed "Bún Chả Obama".',
    },
    bestPlaces: [
      'Bún Chả Hương Liên (Obama) — 24 Lê Văn Hưu, Hai Bà Trưng',
      'Bún Chả 67 — 67 Đinh Tiên Hoàng, Hoàn Kiếm',
      'Bún Chả Tuyết — 21 Nguyễn Hữu Huân, Hoàn Kiếm',
    ],
    priceRange: 'trung bình',
    bestTime: { vi: 'Trưa hoặc chiều tối (11h-21h)', en: 'Lunch or dinner (11 AM - 9 PM)' },
    tips: {
      vi: 'Thả thịt và rau vào bát nước mắm, trộn đều trước khi ăn. Mỗi quán có tỉ lệ chua-ngọt-mặn-cay khác nhau — nếm thử rồi thêm tùy khẩu vị.',
      en: 'Dip pork and herbs into the fish sauce bowl and mix before eating. Each shop has its own sweet-sour-salty-spicy ratio — taste first then adjust.',
    },
    keywords: ['bún chả', 'bun cha', 'thịt nướng', 'grilled pork', 'obama', 'hương liên', 'fish sauce'],
  },
  {
    id: 'banh-mi',
    name: { vi: 'Bánh mì Hà Nội', en: 'Hanoi Banh Mi' },
    description: {
      vi: 'Bánh mì Việt Nam ra đời từ thời Pháp thuộc, kết hợp bánh baguette Pháp với nhân Việt (pate, thịt nguội, chả lụa, dưa leo, đồ chua, rau mùi, ớt). Hà Nội có bánh mì chảo, bánh mì pate trứng ốp la — đặc trưng riêng.',
      en: 'Vietnamese banh mi was born during French colonialism, fusing French baguette with Vietnamese fillings (pâté, cold cuts, chả lụa, cucumber, pickles, cilantro, chili). Hanoi is famous for its bánh mì chảo (pan-fried) and bánh mì pate trứng (pâté with fried egg).',
    },
    origin: {
      vi: 'Bánh mì ra đời khoảng 1950-1954 tại Sài Gòn, lan ra miền Bắc sau 1954. Hà Nội có phiên bản riêng — bánh mì chảo (thịt xào trên chảo nóng với pate, trứng, xúc xích).',
      en: 'Born around 1950-1954 in Saigon, then spread north after 1954. Hanoi has its own version — bánh mì chảo (stir-fried meat in a hot pan with pâté, egg, sausage).',
    },
    bestPlaces: [
      'Bánh Mì 25 — 25 Hàng Cá, Hoàn Kiếm (hơn 30 năm, nổi tiếng nhất)',
      'Bánh Mì Chảo Lý Quốc Sư — trong phố cổ',
      'Bánh Mì Phố Cổ — 11B Hàng Bông',
    ],
    priceRange: 'rẻ',
    bestTime: { vi: 'Sáng hoặc xế chiều (bữa phụ)', en: 'Morning or late afternoon (snack)' },
    tips: {
      vi: 'Bánh mì chảo ăn nóng với tương ớt + đồ chua. Bánh mì thường ăn kèm rau mùi, ớt tươi, nước mắm chua ngọt.',
      en: 'Eat bánh mì chảo hot with chili sauce and pickles. Regular bánh mì goes with cilantro, fresh chili, and a fish-sauce dip.',
    },
    keywords: ['bánh mì', 'banh mi', 'sandwich', 'chảo', 'pate', 'hàng cá'],
  },
  {
    id: 'cha-ca',
    name: { vi: 'Chả cá Lã Vọng', en: 'Cha Ca La Vong' },
    description: {
      vi: 'Cá lăng (hoặc cá quả) tẩm bột nghệ, nướng than, ăn ngay tại bàn trên chảo nóng với hành lá, thì là, bún tươi, rau thơm, mắm tôm. Món signature của Hà Nội.',
      en: 'Catfish (or snakehead) marinated in turmeric, charcoal-grilled, served sizzling at the table with scallions, dill, fresh vermicelli, herbs, and shrimp paste. Hanoi\'s signature dish.',
    },
    origin: {
      vi: 'Ra đời khoảng 1870s tại gia đình họ Đoàn ở phố Chả Cá (sau đổi tên thành phố Lãn Ông vì món này). Tương truyền, món này được làm cho vua Bảo Đại ăn khi ông đến thăm.',
      en: 'Born around the 1870s in the Đoàn family home on Chả Cá street (later renamed Lãn Ông street after the dish). Legend says the dish was made for Emperor Bảo Đại when he visited.',
    },
    bestPlaces: [
      'Chả Cá Lã Vọng — 14 Chả Cá (nay là phố Lãn Ông)',
      'Chả Cá Thanh Long — 21 Lãn Ông',
    ],
    priceRange: 'cao',
    bestTime: { vi: 'Tối (18h-22h)', en: 'Evening (6-10 PM)' },
    tips: {
      vi: 'Ăn tại bàn: cá nướng được bưng lên còn nóng, bạn tự xào với hành + thì là trên chảo. Cuốn vào bún + rau, chấm mắm tôm. Đắt nhưng đáng — đây là món "must try" ở Hà Nội.',
      en: 'Eat at the table: grilled fish arrives sizzling, you stir-fry it with scallions and dill. Wrap in vermicelli + herbs, dip in shrimp paste. Expensive but worth it — a must-try in Hanoi.',
    },
    keywords: ['chả cá', 'cha ca', 'lã vọng', 'cá lăng', 'turmeric', 'lãn ông', 'đặc sản'],
  },
  {
    id: 'ca-phe-trung',
    name: { vi: 'Cà phê trứng', en: 'Egg Coffee' },
    description: {
      vi: 'Cà phê đen nóng + lớp kem trứng đánh bông với đường (hấp cách thuỷ). Vị ngọt béo, thơm nồng, đặc biệt hợp mùa đông Hà Nội.',
      en: 'Hot black coffee topped with steamed whipped egg yolk cream. Sweet, velvety, aromatic — especially suited to Hanoi winters.',
    },
    origin: {
      vi: 'Sáng chế bởi ông Nguyễn Văn Giản năm 1946 tại quán cà phê nhỏ ở phố Nguyễn Hữu Huân — xem chi tiết trong hanoi-stories.',
      en: 'Invented by Mr. Nguyễn Văn Giản in 1946 at a small café on Nguyễn Hữu Huân street — see hanoi-stories for details.',
    },
    bestPlaces: [
      'Cafe Giảng — 39 Nguyễn Hữu Huân (quán gốc, "tổ nghề")',
      'Cafe Đinh — 13 Đinh Tiên Hoàng',
      'Loading T — 8 Chân Cầm (phiên bản sáng tạo)',
    ],
    priceRange: 'trung bình',
    bestTime: { vi: 'Sáng sớm hoặc chiều mát', en: 'Early morning or cool afternoon' },
    tips: {
      vi: 'Đợi 1-2 phút cho lớp kem nổi lên trên. Khuấy đều trước khi uống. Uống nóng.',
      en: 'Wait 1-2 minutes for the cream to rise. Stir well before drinking. Best served hot.',
    },
    keywords: ['cà phê trứng', 'ca phe trung', 'egg coffee', 'giảng', 'nguyễn hữu huân', 'coffee'],
  },
  {
    id: 'banh-cuon',
    name: { vi: 'Bánh cuốn Thanh Trì', en: 'Banh Cuon Thanh Tri' },
    description: {
      vi: 'Bánh từ bột gạo hấp mỏng cuốn nhân thịt lợn băm, mộc nhĩ, hành phi. Ăn nóng với chả lụa, hành phi, nước mắm chua ngọt, đôi khi kèm giá đỗ.',
      en: 'Rice-flour sheets steamed thin, rolled with minced pork, wood-ear mushroom, and fried shallots. Eaten hot with chả lụa, crispy shallots, sweet-sour fish sauce, sometimes bean sprouts.',
    },
    origin: {
      vi: 'Làng bánh cuốn Thanh Trì (ngoại thành Hà Nội) — nghề làm bánh cuốn truyền thống từ thế kỷ 19. Bánh cuốn nổi tiếng vì kỹ thuật tráng bánh mỏng tang bằng tay, hấp trên nồi nước sôi trong vài giây.',
      en: 'Banh cuon craft from Thanh Trì village (suburb of Hanoi) — a tradition since the 19th century. Famous for the hand-spreading technique — pouring batter onto a cloth stretched over boiling water for seconds.',
    },
    bestPlaces: [
      'Bánh Cuốn Thanh Trì — 14 Hàng Gà, Hoàn Kiếm',
      'Bánh Cuốn Bảo Khánh — 32 Lý Quốc Sư',
      'Bánh Cuốn Gia Truyền — 24 Hàng Bông',
    ],
    priceRange: 'rẻ',
    bestTime: { vi: 'Sáng (6h-10h) — bánh cuốn ngon nhất khi vừa hấp', en: 'Morning (6-10 AM) — best when freshly steamed' },
    tips: {
      vi: 'Ăn ngay khi còn nóng, chấm nước mắm chua ngọt. Bánh cuốn thanh trì mỏng hơn bánh cuốn nơi khác, và không có nhân hành — đặc trưng riêng.',
      en: 'Eat while hot, dip in sweet-sour fish sauce. Thanh Trì style is thinner and has no shallot filling — a distinctive feature.',
    },
    keywords: ['bánh cuốn', 'thanh trì', 'hàng gà', 'lý quốc sư', 'rice roll', 'pork'],
  },
  {
    id: 'xoi-xeo',
    name: { vi: 'Xôi xéo Hà Nội', en: 'Xoi Xeo Hanoi' },
    description: {
      vi: 'Xôi nếp trộn nghệ vàng, đỗ xanh bào, hành phi, ruốc (thịt lợn khô xé sợi) hoặc lạp xưởng, giò lụa. Đơn giản, rẻ, no đủ cho bữa sáng.',
      en: 'Turmeric sticky rice mixed with shredded mung bean, crispy shallots, dried shredded pork (ruốc) or sausage, and Vietnamese ham. Simple, cheap, filling — a typical Hanoi breakfast.',
    },
    origin: {
      vi: 'Món ăn đường phố phổ biến ở miền Bắc, đặc biệt Hà Nội. Xôi xéo "vỉa hè" là trải nghiệm thú vị — bà cụ bán trên đường, gói bằng lá chuối hoặc báo cũ, giá chỉ 10-20k.',
      en: 'A popular street food in northern Vietnam, especially Hanoi. Eating xôi xéo from a sidewalk vendor is a classic experience — wrapped in banana leaf or old newspaper, only 10-20k VND.',
    },
    bestPlaces: [
      'Xôi Xéo Hàng Bông — góc Hàng Bông + Lý Quốc Sư',
      'Xôi Yến — 35B Nguyễn Hữu Huân (hơn 30 năm)',
    ],
    priceRange: 'rẻ',
    bestTime: { vi: 'Sáng sớm (5h-9h)', en: 'Early morning (5-9 AM)' },
    tips: {
      vi: 'Ăn nóng. Tìm quán bán buổi sáng trên vỉa hè, gói bằng lá chuối — đó là "xôi xéo Hà Nội" chính hiệu. Đừng hỏi quá nhiều, cứ chỉ tay vào món muốn ăn.',
      en: 'Eat hot. Find a morning sidewalk vendor wrapped in banana leaf — that\'s the authentic Hanoi xôi xéo. Don\'t overthink it, just point at what you want.',
    },
    keywords: ['xôi', 'xôi xéo', 'sticky rice', 'nghệ', 'turmeric', 'ruốc', 'đỗ xanh', 'mung bean'],
  },
];

/** Helper: tìm món ăn theo keyword */
export function findFoodsByKeyword(keyword: string, limit = 3): HanoiFood[] {
  const kw = keyword.toLowerCase().trim();
  if (!kw) return [];
  return HANOI_FOODS
    .map((f) => {
      const score =
        f.keywords.reduce((acc, k) => (k.toLowerCase().includes(kw) || kw.includes(k.toLowerCase()) ? acc + 1 : acc), 0) +
        (f.name.vi.toLowerCase().includes(kw) ? 3 : 0) +
        (f.name.en.toLowerCase().includes(kw) ? 3 : 0);
      return { food: f, score };
    })
    .filter((x) => x.score > 0)
    .sort((a, b) => b.score - a.score)
    .slice(0, limit)
    .map((x) => x.food);
}
