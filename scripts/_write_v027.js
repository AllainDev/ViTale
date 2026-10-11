// scripts/_write_v027.js — V-32.27 Michelin deferred round 2
const fs = require('fs');
const path = require('path');

const venues = [
  {
    vi: {
      topic: 'Bún Chả Chan 114 Mai Hắc Đế Hai Bà Trưng',
      question: 'Kể về Bún Chả Chan ở 114 Mai Hắc Đế, phường Hai Bà Trưng: bún chả Michelin Bib Gourmand 2024+2025, mở 11:00–16:00, hotline 0988 580 059.',
      answer:
        'Bún Chả Chan là quán bún chả nổi tiếng Hà Nội được vinh danh trong danh sách Bib Gourmand Michelin 2024 và 2025, toạ lạc tại số 114 phố Mai Hắc Đế, phường Hai Bà Trưng, gần các trường đại học Bách Khoa và Xây dựng. Quán phục vụ bún chả Hà Nội chuẩn vị với chả viên nướng than hoa, thịt lợn tươi xay nhuyễn với mỡ, chả miếng thái dày ướp nước mắm tỏi đường, nướng trên than hoa; bún tươi rối; rau sống tươi xà lách, húng láng, kinh giới, tía tô; nước chấm pha chua–ngọt–mặn–cay cân bằng với đu đủ xanh và cà rốt bào sợi. Phần ăn ổn, giá bình dân, phục vụ nhanh và niềm nở. Mở cửa 11:00–16:00 hằng ngày (không phục vụ tối), hotline 0988 580 059. Đây là địa chỉ bún chả Hà Nội được Michelin vinh danh, là lựa chọn cho bữa trưa nhanh nhưng chuẩn vị.',
      keywords: 'bún chả chan, 114 mai hắc đế, hai bà trưng, michelin bib gourmand 2024, michelin bib gourmand 2025, bún chả hà nội, bun cha chan, hanoi bun cha michelin',
      sources:
        'https://guide.michelin.com/tw/zh_TW/ha-noi/ha-noi_2974158/restaurant/bun-cha-chan,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Bún Chả Chan 114 Mai Hắc Đế Hai Bà Trưng',
      question: 'Tell me about Bún Chả Chan at 114 Mai Hắc Đế Street, Hai Bà Trưng Ward: bún chả Michelin Bib Gourmand 2024+2025, daily 11:00–16:00, hotline +84 988 580 059.',
      answer:
        'Bún Chả Chan is a celebrated Hà Nội grilled-pork-noodle shop recognised in the Michelin Bib Gourmand list for 2024 and 2025, located at 114 Mai Hắc Đế Street, Hai Bà Trưng Ward, near the Hà Nội University of Science and Technology and the University of Civil Engineering. The shop serves classic Hà Nội bún chả: hand-minced pork patties mixed with pork fat and grilled over real charcoal; thick-cut pork belly slices marinated in fish sauce, garlic and sugar; fresh rice vermicelli; abundant herbs including lettuce, Vietnamese mint, basil and perilla; and a sweet-sour-salty-spicy dipping broth balanced with shredded green papaya and pickled carrot. Generous portions at affordable prices, with fast and friendly service. Open daily 11:00–16:00 (no dinner service), hotline +84 988 580 059. It is a Michelin-celebrated bún chả address and a great pick for a quick but authentic Hà Nội lunch.',
      keywords: 'bun cha chan, 114 mai hac de, hai ba trung, michelin bib gourmand 2024, michelin bib gourmand 2025, hanoi bun cha, bun cha chan hanoi, hanoi bun cha michelin, michelin bun cha',
      sources:
        'https://guide.michelin.com/tw/zh_TW/ha-noi/ha-noi_2974158/restaurant/bun-cha-chan,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: 'Miến Lươn Đông Thịnh 87 Hàng Dầu Hoàn Kiếm',
      question: 'Kể về Miến Lươn Đông Thịnh ở 87 Hàng Dầu, phường Cửa Đông, Hoàn Kiếm: miến lươn Michelin Bib Gourmand 2024+2025, hơn 40 năm tuổi, chuyên lươn đồng chiên giòn, hotline 0986 625 555.',
      answer:
        'Miến Lươn Đông Thịnh là quán miến lươn hơn 40 năm tuổi được vinh danh trong danh sách Bib Gourmand Michelin 2024 và 2025 — là quán miến lươn ĐẦU TIÊN ở Hà Nội nhận vinh danh này. Quán toạ lạc tại số 87 phố Hàng Dầu, phường Cửa Đông, quận Hoàn Kiếm — con phố nổi tiếng với nhiều cửa hàng bánh Trung Thu truyền thống và các quán ăn lâu đời. Đặc trưng: lươn đồng tươi sống chiên giòn rụm, ăn kèm miến dong hoặc bún, nước dùng ngọt thanh từ xương lươn và tôm khô, hành phi thơm, đậu phộng rang. Ba phiên bản chính: miến lươn nước (chan nước dùng), miến lươn trộn (trộn khô với lươn chiên, hành phi, kèm bát nước dùng riêng) và cháo lươn. Hotline 0986 625 555. Đây là viên ngọc quý của phố cổ Hà Nội theo đánh giá của Michelin Guide.',
      keywords: 'miến lươn đông thịnh, 87 hàng dầu, cửa đông, hoàn kiếm, michelin bib gourmand 2024, michelin bib gourmand 2025, miến lươn lâu đời, mien luon dong thịnh, hanoi eel noodle michelin',
      sources:
        'https://guide.michelin.com/vn/en/article/dining-out/michelin-noodles-in-hanoi-on-a-budget,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Miến Lươn Đông Thịnh 87 Hàng Dầu Hoàn Kiếm',
      question: 'Tell me about Miến Lươn Đông Thịnh at 87 Hàng Dầu Street, Cửa Đông Ward, Hoàn Kiếm District: eel-glass-noodle Michelin Bib Gourmand 2024+2025, 40+ years old, deep-fried river eel, hotline +84 986 625 555.',
      answer:
        'Miến Lươn Đông Thịnh is a 40-plus-year-old eel-glass-noodle shop honoured in the Michelin Bib Gourmand list for 2024 and 2025 — the FIRST miến lươn shop in Hà Nội to receive the distinction (followed by Miến Lươn Chân Cầm in 2025). The shop sits at 87 Hàng Dầu Street, Cửa Đông Ward, Hoàn Kiếm District — a street famous for traditional mooncake shops and long-running eateries. Defining traits: live river eel deep-fried until shatteringly crisp, served with dong-glass noodles or rice vermicelli in a clear sweet broth made from eel bones and dried shrimp, garnished with fried shallots and roasted peanuts. Three signature versions: miến lươn nước (broth poured over noodles and eel), miến lươn trộn (dry mixed with crispy eel and fried shallots, broth served separately) and cháo lươn (eel congee). Hotline +84 986 625 555. The Michelin Guide describes it as a precious gem of the Old Quarter.',
      keywords: 'mien luon dong thinh, 87 hang dieu, cua dong, hoan kiem, michelin bib gourmand 2024, michelin bib gourmand 2025, hanoi eel noodle michelin, 40 years eel noodle, mien luon dong thịnh, eel glass noodle hanoi',
      sources:
        'https://guide.michelin.com/vn/en/article/dining-out/michelin-noodles-in-hanoi-on-a-budget,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: 'Phở Bò Ấu Triệu 34 Ấu Triệu Hoàn Kiếm',
      question: 'Kể về Phở Bò Ấu Triệu ở 34 Ấu Triệu, phường Hàng Trống, Hoàn Kiếm: phở bò Michelin Bib Gourmand 2024+2025, một món duy nhất, nước dùng ninh 10 giờ, gần Nhà thờ Lớn.',
      answer:
        'Phở Bò Ấu Triệu là quán phở bò gia đình nổi tiếng Hà Nội, được vinh danh trong danh sách Bib Gourmand Michelin 2024 và 2025, toạ lạc tại số 34 phố Ấu Triệu, phường Hàng Trống, quận Hoàn Kiếm — con phố nhỏ chạy song song với Nhà thờ Lớn Hà Nội, rất khó tìm vì không có biển hiệu. Michelin Guide mô tả "nếu thấy chỗ nào đông nghẹt người địa phương và ghế tràn ra vỉa hè, bạn đã đến đúng nơi". Đặc trưng: chỉ phục vụ một món duy nhất là phở bò, nhưng nước dùng ninh từ xương bò liên tục 10 giờ tạo vị ngọt thanh đậm đà; thịt bò gồm thăn mềm, gầu và gân; bánh phở tươi sợi nhỏ kiểu Hà Nội. Quán mở cả ngày (giờ cụ thể thay đổi theo ngày, cập nhật trên Michelin Guide). Đây là một trong những quán phở bò "must-try" theo Michelin Guide, nằm gần Nhà thờ Lớn và Hồ Hoàn Kiếm.',
      keywords: 'phở bò ấu triệu, 34 ấu triệu, hàng trống, hoàn kiếm, michelin bib gourmand 2024, michelin bib gourmand 2025, phở bò near cathedral, pho bo au trieu, beef pho hanoi michelin',
      sources:
        'https://guide.michelin.com/vn/en/article/dining-out/michelin-noodles-in-hanoi-on-a-budget,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Phở Bò Ấu Triệu 34 Ấu Triệu Hoàn Kiếm',
      question: 'Tell me about Phở Bò Ấu Triệu at 34 Ấu Triệu Street, Hàng Trống Ward, Hoàn Kiếm District: beef phở Michelin Bib Gourmand 2024+2025, single dish, 10-hour bone broth, near St Joseph Cathedral.',
      answer:
        'Phở Bò Ấu Triệu is a celebrated family beef-phở shop recognised in the Michelin Bib Gourmand list for 2024 and 2025, located at 34 Ấu Triệu Street, Hàng Trống Ward, Hoàn Kiếm District — a small street running parallel to St Joseph Cathedral, easy to miss because there is no signage. The Michelin Guide describes it: "if you find somewhere packed with locals and seats spilling onto the street, you\'re in the right place." Defining trait: the shop serves one dish only — beef phở — but the broth is simmered from beef bones for 10 hours, producing a deep, clean, naturally sweet stock. Cuts include tender beef flank, fatty beef and tendon. Fresh thin Hà Nội-style rice noodles. Hours vary by day (see the Michelin Guide listing for current hours). It is one of the Michelin Guide\'s "must-try" beef-phở addresses and sits within walking distance of St Joseph Cathedral and Hoàn Kiếm Lake.',
      keywords: 'pho bo au trieu, 34 au trieu, hang trong, hoan kiem, michelin bib gourmand 2024, michelin bib gourmand 2025, beef pho near cathedral hanoi, beef pho hanoi michelin, pho bo au trieu',
      sources:
        'https://guide.michelin.com/vn/en/article/dining-out/michelin-noodles-in-hanoi-on-a-budget,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: '1946 Cửa Bắc 3 ngõ Yên Thành Ba Đình',
      question: 'Kể về 1946 Cửa Bắc ở 3 ngõ Yên Thành (số 63 Cửa Bắc), phường Quán Thánh, quận Ba Đình: nhà hàng Việt Michelin Bib Gourmand 2023+2024+2025, biệt thự vàng-xanh phong cách 1940s, signature cua rang và cháo.',
      answer:
        '1946 Cửa Bắc là nhà hàng ẩm thực Việt được vinh danh trong danh sách Bib Gourmand Michelin qua các năm 2023, 2024 và 2025 (một trong những quán đầu tiên ở Hà Nội được Michelin vinh danh kể từ khi cẩm nang này xuất hiện tại Việt Nam). Nhà hàng toạ lạc tại số 3 ngõ Yên Thành (một số nguồn ghi số 61-63 Cửa Bắc), phường Quán Thánh, quận Ba Đình, gần Lăng Chủ tịch Hồ Chí Minh và Phủ Toàn Quyền cũ. Không gian nhà hàng nổi bật với biệt thự màu vàng–xanh phong cách thập niên 1940, tạo cảm giác hoài cổ về Hà Nội xưa. Thực đơn phong phú với các món Việt Bắc truyền thống: cua rang (fried crab signature), lẩu cua cháo (cháo cua), bún riêu cua, nem rán, chả cá Lã Vọng, các món cố đô Huế. Hotline 024 6296 1946. Giá tham khảo 150.000–350.000 VND/người. Đây là địa chỉ fine-casual Việt được yêu thích bởi du khách quốc tế và người Hà Nội muốn tìm về hương vị truyền thống.',
      keywords: '1946 cửa bắc, 3 ngõ yên thành, quán thánh, ba đình, michelin bib gourmand 2023, michelin bib gourmand 2024, michelin bib gourmand 2025, nhà hàng việt truyền thống, 1946 cua bac, vintage vietnamese restaurant',
      sources:
        'https://guide.michelin.com/th/en/article/travel/2-days-in-hanoi,https://guide.michelin.com/vn/en/article/dining-out/13-bib-gourmand-hanoi,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: '1946 Cửa Bắc 3 ngõ Yên Thành Ba Đình',
      question: 'Tell me about 1946 Cửa Bắc at 3 Yên Thành Alley (61 Cửa Bắc Street), Quán Thánh Ward, Ba Đình District: Vietnamese restaurant Michelin Bib Gourmand 2023+2024+2025, 1940s yellow-green villa, signature fried crab and crab congee.',
      answer:
        '1946 Cửa Bắc is a celebrated Vietnamese restaurant recognised in the Michelin Bib Gourmand list across 2023, 2024 and 2025 — among the very first Hà Nội venues to be honoured when the guide launched in Việt Nam. The restaurant sits at 3 Yên Thành Alley (some sources also note 61-63 Cửa Bắc Street), Quán Thánh Ward, Ba Đình District, near the Hồ Chí Minh Mausoleum complex and the former Governor\'s Palace. The interior is a striking 1940s yellow-and-green villa that evokes old Hà Nội. The menu gathers classic Northern Vietnamese dishes: signature fried crab (cua rang) and crab-rice-porridge hotpot (lẩu cua cháo), bún riêu cua, nem rán, chả cá Lã Vọng, and select Huế royal-court dishes. Hotline 024 6296 1946. Reference price 150,000–350,000 VND per person. It is a beloved Vietnamese fine-casual destination, popular with international travellers and Hà Nội diners seeking traditional flavours.',
      keywords: '1946 cua bac, 3 yen thanh alley, quan thanh, ba dinh, michelin bib gourmand 2023, michelin bib gourmand 2024, michelin bib gourmand 2025, vietnamese traditional restaurant, vintage vietnamese restaurant hanoi, fried crab hanoi',
      sources:
        'https://guide.michelin.com/th/en/article/travel/2-days-in-hanoi,https://guide.michelin.com/vn/en/article/dining-out/13-bib-gourmand-hanoi,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: 'Xới Cơm 107 ngõ 36 Láng Hạ Đống Đa',
      question: 'Kể về Xới Cơm ở 107 ngõ 36 Láng Hạ, phường Láng Hạ, Đống Đa: cơm gia đình Bắc Bộ Michelin Bib Gourmand 2023+2024+2025, không gian vintage Hà Nội 1980s-90s, mở 10:00-14:00 và 17:00-21:30.',
      answer:
        'Xới Cơm là nhà hàng cơm gia đình Bắc Bộ được vinh danh trong danh sách Bib Gourmand Michelin qua các năm 2023, 2024 và 2025, toạ lạc tại số 107 ngõ 36 phố Láng Hạ, phường Láng Hạ, quận Đống Đa. Không gian nhà hàng thiết kế vintage gợi nhớ các căn nhà Hà Nội thập niên 1980–1990 với bàn ghế gỗ, đèn vàng, tường cũ kỹ, tạo cảm giác ấm cúng và hoài cổ. Thực đơn là sự kết hợp của các món cơm gia đình Việt Nam: cơm tấm sườn bì chả, cơm gà Hải Nam, cơm thịt kho trứng, cơm bò xào, cơm cá kho, canh chua, rau xào. Giá tham khảo 50.000–120.000 VND/người. Mở cửa 10:00–14:00 và 17:00–21:30 hằng ngày, hotline 0866 810 736. Đây là địa chỉ được Michelin Guide mô tả là "hương vị cơm nhà Bắc Bộ chính gốc giữa lòng Đống Đa", phù hợp cho bữa trưa văn phòng và bữa tối gia đình.',
      keywords: 'xới cơm, 107 ngõ 36 láng hạ, đống đa, michelin bib gourmand 2023, michelin bib gourmand 2024, michelin bib gourmand 2025, cơm gia đình bắc bộ, xoi com, hanoi family rice michelin',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/xoi-com,https://guide.michelin.com/vn/en/article/dining-out/13-bib-gourmand-hanoi,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Xới Cơm 107 ngõ 36 Láng Hạ Đống Đa',
      question: 'Tell me about Xới Cơm at 107 Lane 36 Láng Hạ Street, Láng Hạ Ward, Đống Đa District: Northern Vietnamese family rice Michelin Bib Gourmand 2023+2024+2025, 1980s–90s Hà Nội vintage interior, daily 10:00–14:00 and 17:00–21:30.',
      answer:
        'Xới Cơm is a Northern Vietnamese family-rice restaurant recognised in the Michelin Bib Gourmand list across 2023, 2024 and 2025, located at 107 Lane 36 Láng Hạ Street, Láng Hạ Ward, Đống Đa District. The dining room is designed in vintage style evocative of Hà Nội homes of the 1980s–90s — wooden tables and chairs, warm amber lighting, time-worn walls — creating a cosy, nostalgic feel. The menu centres on classic Vietnamese family rice plates: broken rice with grilled pork chops and egg, Hải Nam chicken rice, braised pork belly with egg, stir-fried beef rice, fish braised in caramel, sour soup, stir-fried greens. Reference price 50,000–120,000 VND per person. Open daily 10:00–14:00 and 17:00–21:30, hotline 0866 810 736. The Michelin Guide describes it as "authentic Northern Vietnamese home-cooking flavours in the heart of Đống Đa", well suited to office lunches and family dinners.',
      keywords: 'xoi com, 107 lane 36 lang ha, dong da, michelin bib gourmand 2023, michelin bib gourmand 2024, michelin bib gourmand 2025, northern vietnamese family rice, hanoi family rice michelin, xoi com michelin, dong da rice restaurant',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/xoi-com,https://guide.michelin.com/vn/en/article/dining-out/13-bib-gourmand-hanoi,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: 'The East 5B Tông Duy Tân Hoàn Kiếm',
      question: 'Kể về The East ở 5B Tông Duy Tân, phường Hoàn Kiếm: nhà hàng Vietnamese Contemporary Michelin Selected 2023+2024+2025, mở 11:00-14:30 và 17:30-22:00, hotline 0963 733 797.',
      answer:
        'The East là nhà hàng Vietnamese Contemporary được vinh danh trong danh sách Michelin Selected tại Hà Nội qua các năm 2023, 2024 và 2025, toạ lạc tại số 5B phố Tông Duy Tân, phường Hoàn Kiếm — con phố yên tĩnh nằm giữa khu phố cổ và phố Pháp, gần Hồ Hoàn Kiếm và Nhà hát Lớn. Không gian nhà hàng thiết kế hiện đại pha trộn truyền thống Việt, đèn vàng ấm, tường gạch trần, bàn ghế gỗ tối giản. Thực đơn là sáng tạo đương đại dựa trên nguyên liệu Việt Nam: bò Wagyu Hà Nội với sốt tiêu đen, cá hồi áp chảo với miso, phở Wagyu (phiên bản cao cấp), gỏi cuốn sáng tạo, chè chuối nướng với kem dừa. Giá tham khảo 800.000–2.000.000 VND/người. Mở cửa 11:00–14:30 và 17:30–22:00 hằng ngày, hotline 0963 733 797. Đây là địa chỉ fine-casual Việt đương đại, phù hợp cho các bữa ăn đặc biệt và hẹn hò.',
      keywords: 'the east, 5B tông duy tân, hoàn kiếm, michelin selected 2023, michelin selected 2024, michelin selected 2025, vietnamese contemporary, the east hanoi, modern vietnamese hanoi',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/the-east,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'The East 5B Tông Duy Tân Hoàn Kiếm',
      question: 'Tell me about The East at 5B Tông Duy Tân Street, Hoàn Kiếm Ward: Vietnamese Contemporary Michelin Selected 2023+2024+2025, daily 11:00–14:30 and 17:30–22:00, hotline +84 963 733 797.',
      answer:
        'The East is a Vietnamese Contemporary restaurant honoured in the Michelin Selected list for Hà Nội across 2023, 2024 and 2025, located at 5B Tông Duy Tân Street, Hoàn Kiếm Ward — a quiet street between the Old Quarter and the French Quarter, close to Hoàn Kiếm Lake and the Opera House. The dining room blends contemporary design with traditional Vietnamese accents: warm amber lighting, exposed brick, minimal dark-wood furniture. The menu is a modern reinterpretation of Việt Nam using local ingredients: Hà Nội Wagyu beef with black-pepper sauce, pan-seared salmon with miso, a luxury phở with Wagyu, creative gỏi cuốn, baked banana pudding with coconut ice cream. Reference price 800,000–2,000,000 VND per person. Open daily 11:00–14:30 and 17:30–22:00, hotline +84 963 733 797. It is a refined Vietnamese fine-casual address suited to special occasions and date nights.',
      keywords: 'the east, 5B tong duy tan, hoan kiem, michelin selected 2023, michelin selected 2024, michelin selected 2025, vietnamese contemporary, modern vietnamese hanoi, the east hanoi, contemporary vietnamese michelin',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/the-east,https://vietnamtourism.gov.vn/post/63234'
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
-- V-32.27 -- KB food Michelin deferred round 2 (Bib Gourmand + Selected)
-- =============================================================
-- V-32.27 = 6 venues deferred from V-32.25 (Bib Gourmand + Michelin Selected):
--
-- 6 venues × vi+en = 12 rows:
--  1. Bún Chả Chan          (114 Mai Hắc Đế, Hai Bà Trưng)     Bib Gourmand 2024+2025
--  2. Miến Lươn Đông Thịnh  (87 Hàng Dầu, Hoàn Kiếm)          Bib Gourmand 2024+2025
--  3. Phở Bò Ấu Triệu      (34 Ấu Triệu, Hoàn Kiếm)           Bib Gourmand 2024+2025
--  4. 1946 Cửa Bắc         (3 ngõ Yên Thành, Ba Đình)         Bib Gourmand 2023+2024+2025
--  5. Xới Cơm              (107 ngõ 36 Láng Hạ, Đống Đa)       Bib Gourmand 2023+2024+2025
--  6. The East             (5B Tông Duy Tân, Hoàn Kiếm)         Michelin Selected 2023+2024+2025
--
-- Skip (already covered earlier, or duplicate address):
--   - Tuyết Bún Chả 34 = Bún chả Tuyết (V-32.23 Ba Đình — same shop)
--   - Chào Bạn 98 Tô Ngọc Vân (Tây Hồ — out of central Hà Nội scope)
--   - Hanoi Garden (Michelin Selected — deferred to later round)
--   - Sol Kitchen & Bar, Lamai Garden (Michelin Selected — deferred)
--   - Phở 10 Lý Quốc Sư (Hoàn Kiếm) — close to V-32.19 Phở Bát Đàn area
--
-- Run:
--   docker exec -i vitale_db psql -U postgres -d vitale_db \\
--     -v ON_ERROR_STOP=1 -f /tmp/insert_kb_v027.sql

BEGIN;

DELETE FROM hanoi_knowledge
WHERE category = 'food'
  AND topic IN (
    'Bún Chả Chan 114 Mai Hắc Đế Hai Bà Trưng',
    'Miến Lươn Đông Thịnh 87 Hàng Dầu Hoàn Kiếm',
    'Phở Bò Ấu Triệu 34 Ấu Triệu Hoàn Kiếm',
    '1946 Cửa Bắc 3 ngõ Yên Thành Ba Đình',
    'Xới Cơm 107 ngõ 36 Láng Hạ Đống Đa',
    'The East 5B Tông Duy Tân Hoàn Kiếm'
  );

`;

const sql = header + rows.join('\n\n') + '\n\nCOMMIT;\n';

const outPath = path.join(__dirname, 'insert_kb_v027.sql');
fs.writeFileSync(outPath, sql, { encoding: 'utf8' });
console.log(`Wrote ${outPath} (${sql.length} chars, ${rows.length} INSERTs)`);