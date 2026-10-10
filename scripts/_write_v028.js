// scripts/_write_v028.js — V-32.28 Michelin deferred round 3 (final)
const fs = require('fs');
const path = require('path');

const venues = [
  {
    vi: {
      topic: 'Hanoi Garden 36 Hàng Mành Hoàn Kiếm',
      question: 'Kể về Hanoi Garden ở 36 Hàng Mành, phường Hàng Gai, Hoàn Kiếm: nhà hàng Việt Michelin Selected, không gian sân vườn, mở 11:00-14:00, website hanoigarden.vn.',
      answer:
        'Hanoi Garden là nhà hàng ẩm thực Việt truyền thống được vinh danh trong danh sách Michelin Selected tại Hà Nội qua các năm 2023, 2024 và 2025, toạ lạc tại số 36 phố Hàng Mành, phường Hàng Gai, quận Hoàn Kiếm — gần Hồ Hoàn Kiếm và Nhà thờ Lớn. Nhà hàng có không gian sân vườn xanh mát với cây cối, hồ cá, phù hợp cho bữa trưa thư giãn giữa lòng phố cổ. Thực đơn phong phú các món Việt Bắc truyền thống: bún chả Hà Nội, chả cá Lã Vọng, bún riêu cua, phở bò, gỏi cuốn, cơm tấm, lẩu. Giá tham khảo 150.000–350.000 VND/người. Mở cửa 11:00–14:00 hằng ngày (bữa trưa), hotline 024 3824 3402, website hanoigarden.vn. Đây là địa chỉ ẩm thực Việt truyền thống được ưa chuộng bởi du khách quốc tế và dân văn phòng khu Hoàn Kiếm, lý tưởng cho bữa trưa họp mặt đối tác và gia đình.',
      keywords: 'hanoi garden, 36 hàng mành, hàng gai, hoàn kiếm, michelin selected 2023, michelin selected 2024, michelin selected 2025, nhà hàng việt truyền thống, hanoi garden restaurant, vietnamese restaurant hanoi garden',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/hanoi-garden,https://mapstr.com/place/N9EmXl7ymfg/hanoi-garden-restaurant-ha-noi-restaurant--vietnamien-asiatique-casual,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Hanoi Garden 36 Hàng Mành Hoàn Kiếm',
      question: 'Tell me about Hanoi Garden at 36 Hàng Mành Street, Hàng Gai Ward, Hoàn Kiếm District: Vietnamese restaurant Michelin Selected 2023+2024+2025, garden terrace, daily 11:00–14:00, website hanoigarden.vn.',
      answer:
        'Hanoi Garden is a traditional Vietnamese restaurant honoured in the Michelin Selected list for Hà Nội across 2023, 2024 and 2025, located at 36 Hàng Mành Street, Hàng Gai Ward, Hoàn Kiếm District — close to Hoàn Kiếm Lake and St Joseph Cathedral. The restaurant features a lush garden terrace with greenery and a koi pond, ideal for a relaxed lunch in the heart of the Old Quarter. The menu gathers classic Northern Vietnamese dishes: Hà Nội bún chả, chả cá Lã Vọng, bún riêu cua, beef phở, fresh summer rolls, broken rice and hotpot. Reference price 150,000–350,000 VND per person. Open daily 11:00–14:00 (lunch service), hotline +84 24 3824 3402, website hanoigarden.vn. It is a beloved Vietnamese address for international visitors and Hoàn Kiếm office workers, perfect for client lunches and family gatherings.',
      keywords: 'hanoi garden, 36 hang manh, hang gai, hoan kiem, michelin selected 2023, michelin selected 2024, michelin selected 2025, vietnamese traditional restaurant, garden terrace hanoi, hanoi garden restaurant',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/hanoi-garden,https://mapstr.com/place/N9EmXl7ymfg/hanoi-garden-restaurant-ha-noi-restaurant--vietnamien-asiatique-casual,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: 'Lamai Garden 36B Đê Quai Tây Hồ',
      question: 'Kể về Lamai Garden ở 36B Đê Quai, phường Tây Hồ: nhà hàng farm-to-table Michelin Green Star 2025 + 1 Sao, ẩm thực Việt đương đại, nguyên liệu từ farm riêng.',
      answer:
        'Lamai Garden là nhà hàng Vietnamese Contemporary farm-to-table được vinh danh đồng thời cả 1 Sao Michelin và Michelin Green Star 2025 (mới) — một trong những nhà hàng đầu tiên ở Việt Nam nhận Green Star cho phong cách bền vững, toạ lạc tại số 36B phố Đê Quai, phường Tây Hồ, quận Tây Hồ. Không gian nhà hàng trong khu vườn yên tĩnh, view hồ Tây và sông Hồng. Đặc trưng: nguyên liệu từ trang trại riêng của nhà hàng ở ngoại ô Hà Nội và các hợp tác xã nông nghiệp bền vững; thực đơn đương đại theo mùa, sáng tạo, kết hợp kỹ thuật Âu và nguyên liệu Việt; giảm thiểu rác thải, sử dụng bao bì thân thiện môi trường. Các món signature bao gồm rau củ hữu cơ nướng than, cá sông Hồng áp chảo với sốt rau củ, bò Wagyu với risotto hạt sen. Giá tham khảo 1.500.000–3.000.000 VND/người. Mở cửa thứ 2–6: 18:00–23:30; thứ 6 trưa 11:00–15:00; thứ 7–CN đóng cửa, hotline 0961 676 448. Đây là lựa chọn hàng đầu cho bữa tối fine dining bền vững tại Hà Nội.',
      keywords: 'lamai garden, 36B đê quai, tây hồ, michelin green star 2025, 1 sao michelin, farm to table hà nội, nhà hàng bền vững, vietnamese contemporary, sustainable restaurant hanoi, lamai garden tay ho',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/lamai-garden,https://autourasia.com/top-20-vietnam-michelin-guide-restaurants-b2137.html,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Lamai Garden 36B Đê Quai Tây Hồ',
      question: 'Tell me about Lamai Garden at 36B Đê Quai Street, Tây Hồ Ward, Tây Hồ District: farm-to-table Vietnamese Contemporary with Michelin Green Star 2025 + 1 Star, ingredients from the restaurant\'s own farm.',
      answer:
        'Lamai Garden is a Vietnamese Contemporary farm-to-table restaurant honoured with both One MICHELIN Star and the Michelin Green Star 2025 (new) — among the very first restaurants in Việt Nam to receive the Green Star for sustainable gastronomy. The restaurant sits at 36B Đê Quai Street, Tây Hồ Ward, Tây Hồ District, in a quiet garden setting with views of West Lake and the Red River. Defining traits: ingredients from the restaurant\'s own farm in Hà Nội\'s outskirts and from sustainable agricultural cooperatives; a seasonal contemporary menu that fuses European technique with Vietnamese ingredients; a strong commitment to waste reduction and eco-friendly packaging. Signature dishes include charcoal-grilled organic vegetables, pan-seared Red River fish with herb sauce and Wagyu beef with lotus-seed risotto. Reference price 1,500,000–3,000,000 VND per person. Open Mon–Thu 18:00–23:30, Fri 11:00–15:00, Sat–Sun closed. Hotline +84 961 676 448. It is the top pick for sustainable fine dining in Hà Nội.',
      keywords: 'lamai garden, 36B de quai, tay ho, michelin green star 2025, 1 michelin star, farm to table hanoi, sustainable restaurant hanoi, vietnamese contemporary tay ho, lamai garden sustainable',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/lamai-garden,https://autourasia.com/top-20-vietnam-michelin-guide-restaurants-b2137.html,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: 'Chào Bạn 98 Tô Ngọc Vân Tây Hồ',
      question: 'Kể về Chào Bạn ở 98 Tô Ngọc Vân, phường Tây Hồ: nhà hàng Việt Michelin Bib Gourmand 2025, mở 11:30-22:30, hotline 024 3633 3435.',
      answer:
        'Chào Bạn là nhà hàng ẩm thực Việt được vinh danh trong danh sách Bib Gourmand Michelin 2025 tại Hà Nội, toạ lạc tại số 98 phố Tô Ngọc Vân, phường Tây Hồ, quận Tây Hồ — con phố chạy dọc bờ Hồ Tây, một trong những vị trí đẹp nhất Hà Nội. Không gian nhà hàng hiện đại pha trộn truyền thống Việt, ánh sáng tự nhiên, view Hồ Tây. Thực đơn phong phú với các món Việt Bắc và Việt Nam hiện đại: bún chả Hà Nội, chả cá Lã Vọng, bún riêu cua, phở bò, nem rán, các món cơm gia đình, cùng các phiên bản sáng tạo đương đại. Giá tham khảo 100.000–300.000 VND/người. Mở cửa 11:30–22:30 hằng ngày, hotline 024 3633 3435. Đây là lựa chọn phổ biến cho cả dân địa phương và du khách quốc tế muốn thưởng thức ẩm thực Việt chuẩn Michelin view Hồ Tây.',
      keywords: 'chào bạn, 98 tô ngọc vân, tây hồ, michelin bib gourmand 2025, nhà hàng việt view hồ tây, chao ban hanoi, vietnamese restaurant west lake, michelin tay ho',
      sources:
        'https://guide.michelin.com/kr/ko/ha-noi/ha-noi_2974158/restaurant/chao-ban,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Chào Bạn 98 Tô Ngọc Vân Tây Hồ',
      question: 'Tell me about Chào Bạn at 98 Tô Ngọc Vân Street, Tây Hồ Ward, Tây Hồ District: Vietnamese restaurant Michelin Bib Gourmand 2025, daily 11:30–22:30, hotline +84 24 3633 3435.',
      answer:
        'Chào Bạn is a Vietnamese restaurant recognised in the Michelin Bib Gourmand 2025 list for Hà Nội, located at 98 Tô Ngọc Vân Street, Tây Hồ Ward, Tây Hồ District — a road running along the shore of West Lake, among the most scenic stretches in the city. The dining room blends modern and traditional Vietnamese design with natural light and West Lake views. The menu gathers Northern Vietnamese classics and modern Vietnamese dishes: Hà Nội bún chả, chả cá Lã Vọng, bún riêu cua, beef phở, nem rán, family-style rice dishes and creative modern twists. Reference price 100,000–300,000 VND per person. Open daily 11:30–22:30, hotline +84 24 3633 3435. It is a popular pick for both residents and international visitors who want Michelin-grade Vietnamese food with West Lake views.',
      keywords: 'chao ban, 98 to ngoc van, tay ho, michelin bib gourmand 2025, vietnamese restaurant west lake, chao ban hanoi, tay ho michelin vietnamese, west lake restaurant michelin',
      sources:
        'https://guide.michelin.com/kr/ko/ha-noi/ha-noi_2974158/restaurant/chao-ban,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: 'Bánh Cuốn Bà Hoành 66 Tô Hiến Thành Hai Bà Trưng',
      question: 'Kể về Bánh Cuốn Bà Hoành ở 66 Tô Hiến Thành, phường Bùi Thị Xuân, Hai Bà Trưng: bánh cuốn Michelin Bib Gourmand, bánh tráng hấp tại chỗ nhân nấm shiitake thịt heo, hotline 0989 083 570.',
      answer:
        'Bánh Cuốn Bà Hoành là một trong những quán bánh cuốn đông khách nhất Hà Nội, được vinh danh trong danh sách Bib Gourmand Michelin, toạ lạc tại số 66 phố Tô Hiến Thành, phường Bùi Thị Xuân, quận Hai Bà Trưng — gần ga Hà Nội và phố cổ. Michelin Guide mô tả "đây là một trong những quán đông đúc nhất khu vực nhờ bánh cuốn — món bánh tráng hấp". Công thức: bánh tráng gạo được hấp tại chỗ ngay khi khách gọi, mỏng tang, nhân thịt lợn xay trộn nấm shiitake thái nhỏ, cuốn chặt tay, ăn kèm chả lụa, hành phi thơm, nước mắm chua ngọt pha chuẩn vị. Ngoài ra quán còn phục vụ bún chả, bún thang, các món ăn sáng. Mở cửa 06:00–20:00 hằng ngày, hotline 0989 083 570. Đây là điểm đến quen thuộc của người dân Hai Bà Trưng và du khách muốn thưởng thức bánh cuốn chuẩn Michelin giữa lòng Hà Nội.',
      keywords: 'bánh cuốn bà hoành, 66 tô hiến thành, bùi thị xuân, hai bà trưng, michelin bib gourmand, bánh cuốn hà nội, banh cuon ba hoanh, hanoi steamed rice roll michelin, shiitake pork banh cuon',
      sources:
        'https://guide.michelin.com/br/pt_BR/ha-noi/ha-noi_2974158/restaurant/banh-cuon-ba-hoanh,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Bánh Cuốn Bà Hoành 66 Tô Hiến Thành Hai Bà Trưng',
      question: 'Tell me about Bánh Cuốn Bà Hoành at 66 Tô Hiến Thành Street, Bùi Thị Xuân Ward, Hai Bà Trưng District: bánh cuốn Michelin Bib Gourmand, fresh-steamed sheets with shiitake-pork filling, hotline +84 989 083 570.',
      answer:
        'Bánh Cuốn Bà Hoành is among Hà Nội\'s busiest bánh cuốn shops, recognised in the Michelin Bib Gourmand list, located at 66 Tô Hiến Thành Street, Bùi Thị Xuân Ward, Hai Bà Trưng District — close to Hà Nội Station and the Old Quarter. The Michelin Guide describes it: "this is one of the most popular shops in the area because of its bánh cuốn — the steamed rice-roll speciality." Method: rice sheets are steamed to order, paper-thin, rolled tightly around a filling of minced pork mixed with finely chopped shiitake mushrooms. Served with chả lụa, golden fried shallots and a classic sweet-sour fish sauce. The shop also offers bún chả and bún thang and other breakfast staples. Open daily 06:00–20:00, hotline +84 989 083 570. It is a familiar stop for residents of Hai Bà Trưng and for visitors who want Michelin-recognised bánh cuốn in central Hà Nội.',
      keywords: 'banh cuon ba hoanh, 66 to hien thanh, bui thi xuan, hai ba trung, michelin bib gourmand, hanoi steamed rice roll michelin, shiitake pork banh cuon, banh cuon ba hoanh michelin, hanoi banh cuon',
      sources:
        'https://guide.michelin.com/br/pt_BR/ha-noi/ha-noi_2974158/restaurant/banh-cuon-ba-hoanh,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: 'Phở Gà Châm 64-68 Yên Ninh Ba Đình',
      question: 'Kể về Phở Gà Châm ở 64-68 Yên Ninh, phường Ba Đình: phở gà Michelin Selected, mở đến 14:00 chiều, địa chỉ gần Hồ Tây.',
      answer:
        'Phở Gà Châm là quán phở gà được vinh danh trong danh sách Michelin Selected tại Hà Nội, toạ lạc tại số 64-68 phố Yên Ninh, phường Ba Đình, quận Ba Đình — con phố nằm trong khu vực gần Hồ Tây và đền Quán Thánh. Michelin Guide mô tả "quán phở gà lý tưởng cho bữa sáng chính gốc Hà Nội, mở đến 14:00 chiều". Công thức phở gà truyền thống: nước dùng trong ngọt thanh từ xương gà và gừng nướng, thịt gà ta xé hoặc chặt miếng, bánh phở tươi sợi nhỏ, hành lá, rau mùi. Phần ăn khá lớn, giá bình dân. Quán phục vụ từ sáng đến 14:00 (giờ cụ thể thay đổi theo ngày), là điểm đến quen thuộc của cư dân quanh Hồ Tây và Ba Đình cho bữa sáng/trưa nhanh nhưng đảm bảo chất lượng.',
      keywords: 'phở gà châm, 64-68 yên ninh, ba đình, michelin selected, phở gà hà nội, pho ga cham, yen ninh street pho ga, michelin pho ga, hanoi chicken pho michelin selected',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/pho-ga-cham-yen-ninh-street,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Phở Gà Châm 64-68 Yên Ninh Ba Đình',
      question: 'Tell me about Phở Gà Châm at 64-68 Yên Ninh Street, Ba Đình Ward, Ba Đình District: chicken phở Michelin Selected, open until 14:00, near West Lake.',
      answer:
        'Phở Gà Châm is a chicken-phở shop honoured in the Michelin Selected list for Hà Nội, located at 64-68 Yên Ninh Street, Ba Đình Ward, Ba Đình District — close to West Lake and Quán Thánh Temple. The Michelin Guide describes it as "this stall, perfect for an authentic breakfast experience in Hanoi, is open until 14:00." The recipe follows traditional Hà Nội chicken-phở method: clear, lightly sweet broth simmered from chicken bones with roasted ginger, hand-shredded or chopped free-range chicken, fresh thin rice noodles, scallion and coriander. Generous portions at an affordable price. Service runs from morning until 14:00 (hours vary by day — see the Michelin Guide for current schedule). It is a familiar spot for West Lake and Ba Đình residents who want a quick but reliably good breakfast or brunch.',
      keywords: 'pho ga cham, 64-68 yen ninh, ba dinh, michelin selected, hanoi chicken pho, yen ninh street pho ga, michelin pho ga, hanoi chicken pho michelin selected, ba dinh pho ga',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/pho-ga-cham-yen-ninh-street,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: 'Vien Dining 3 ngõ Bà Triệu Hai Bà Trưng',
      question: 'Kể về Vien Dining ở 3 ngõ Bà Triệu, phường Hai Bà Trưng: nhà hàng hải sản Michelin Selected 2023+2024+2025, thứ 2 nghỉ, mở 11:00-14:30 và 18:00-22:00, hotline 0388 451 919.',
      answer:
        'Vien Dining là nhà hàng hải sản được vinh danh trong danh sách Michelin Selected tại Hà Nội qua các năm 2023, 2024 và 2025, toạ lạc tại số 3 ngõ Bà Triệu, phường Hai Bà Trưng, quận Hai Bà Trưng — khu vực gần Nhà hát Lớn và Hồ Hoàn Kiếm. Không gian nhà hàng thiết kế hiện đại, tinh tế, với ánh sáng vàng ấm và view thành phố. Đặc trưng: hải sản tươi sống nhập khẩu (tôm hùm, cua hoàng đế, cá chẽm, cá hồi) chế biến theo phong cách Việt–Âu đương đại. Thực đơn thay đổi theo mùa hải sản, các món signature gồm sashimi tôm hùm, cua rang me, cá hồi áp chảo với sốt teriyaki, lẩu hải sản. Giá tham khảo 1.000.000–2.500.000 VND/người. Mở cửa thứ 3–CN 11:00–14:30 và 18:00–22:00 (thứ 2 đóng cửa), hotline 0388 451 919. Đây là lựa chọn hàng đầu cho thực khách yêu thích hải sản cao cấp giữa trung tâm Hà Nội.',
      keywords: 'vien dining, 3 ngõ bà triệu, hai bà trưng, michelin selected 2023, michelin selected 2024, michelin selected 2025, nhà hàng hải sản hà nội, vien dining seafood, seafood restaurant hai ba trung',
      sources:
        'https://guide.michelin.com/hk/zh_HK/ha-noi/ha-noi_2974158/restaurant/vien-dining,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Vien Dining 3 ngõ Bà Triệu Hai Bà Trưng',
      question: 'Tell me about Vien Dining at 3 Bà Triệu Alley, Hai Bà Trưng Ward: seafood restaurant Michelin Selected 2023+2024+2025, closed Monday, daily 11:00–14:30 and 18:00–22:00, hotline +84 388 451 919.',
      answer:
        'Vien Dining is a seafood restaurant honoured in the Michelin Selected list for Hà Nội across 2023, 2024 and 2025, located at 3 Bà Triệu Alley, Hai Bà Trưng Ward, Hai Bà Trưng District — close to the Hanoi Opera House and Hoàn Kiếm Lake. The dining room is modern and refined with warm amber lighting and city views. Defining traits: fresh imported seafood (lobster, king crab, sea bass, salmon) prepared in contemporary Vietnamese–European style. The menu changes with the seafood season; signature dishes include lobster sashimi, tamarind-glazed crab, pan-seared salmon with teriyaki sauce and seafood hotpot. Reference price 1,000,000–2,500,000 VND per person. Open Tuesday through Sunday 11:00–14:30 and 18:00–22:00 (closed Monday), hotline +84 388 451 919. It is the top seafood pick for diners who want premium ingredients in central Hà Nội.',
      keywords: 'vien dining, 3 ba trieu alley, hai ba trung, michelin selected 2023, michelin selected 2024, michelin selected 2025, seafood restaurant hanoi, vien dining seafood, hai ba trung seafood, hanoi seafood michelin',
      sources:
        'https://guide.michelin.com/hk/zh_HK/ha-noi/ha-noi_2974158/restaurant/vien-dining,https://vietnamtourism.gov.vn/post/63234'
    }
  }
];

function escape(s) {
  return s.replace(/'/g, "''");
}

const rows = [];
for (const v of venues) {
  for (const lang of ['vi', 'en']) {
    const e = v[lang];
    rows.push(
      `INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (gen_random_uuid(), 'food', '${escape(e.topic)}', '${escape(e.question)}', '${escape(e.answer)}', '${escape(e.keywords)}', '${lang}', '${escape(e.sources)}', true, now());`
    );
  }
}

const header = `-- =============================================================
-- V-32.28 -- KB food Michelin deferred round 3 (final)
-- =============================================================
-- V-32.28 = 6 venues deferred from V-32.25 (1 Star + Green Star + Bib Gourmand + Selected):
--
-- 6 venues × vi+en = 12 rows:
--  1. Hanoi Garden        (36 Hàng Mành, Hoàn Kiếm)            Michelin Selected 2023+2024+2025
--  2. Lamai Garden        (36B Đê Quai, Tây Hồ)                  Michelin Green Star 2025 + 1 Star
--  3. Chào Bạn            (98 Tô Ngọc Vân, Tây Hồ)                Bib Gourmand 2025
--  4. Bánh Cuốn Bà Hoành  (66 Tô Hiến Thành, Hai Bà Trưng)        Bib Gourmand 2023+2024+2025
--  5. Phở Gà Châm         (64-68 Yên Ninh, Ba Đình)               Michelin Selected
--  6. Vien Dining         (3 ngõ Bà Triệu, Hai Bà Trưng)          Michelin Selected 2023+2024+2025
--
-- Skip (out of Hà Nội scope, duplicate, or non-food):
--   - Sol Kitchen & Bar (Ho Chi Minh City only)
--   - Senté (deferred — eat-clean vegetarian Hà Nội)
--
-- Sources tier 1: guide.michelin.com (official)
-- Sources tier 2: vietnamtourism.gov.vn, autourasia.com, vnexpress.net, mapstr.com
--
-- Run:
--   docker exec -i vitale_db psql -U postgres -d vitale_db \\
--     -v ON_ERROR_STOP=1 -f /tmp/insert_kb_v028.sql

BEGIN;

DELETE FROM hanoi_knowledge
WHERE category = 'food'
  AND topic IN (
    'Hanoi Garden 36 Hàng Mành Hoàn Kiếm',
    'Lamai Garden 36B Đê Quai Tây Hồ',
    'Chào Bạn 98 Tô Ngọc Vân Tây Hồ',
    'Bánh Cuốn Bà Hoành 66 Tô Hiến Thành Hai Bà Trưng',
    'Phở Gà Châm 64-68 Yên Ninh Ba Đình',
    'Vien Dining 3 ngõ Bà Triệu Hai Bà Trưng'
  );

`;

const sql = header + rows.join('\n\n') + '\n\nCOMMIT;\n';

const outPath = path.join(__dirname, 'insert_kb_v028.sql');
fs.writeFileSync(outPath, sql, { encoding: 'utf8' });
console.log(`Wrote ${outPath} (${sql.length} chars, ${rows.length} INSERTs)`);