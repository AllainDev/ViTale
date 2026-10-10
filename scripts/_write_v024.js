// scripts/_write_v024.js — V-32.24 Đống Đa 6 venues × vi+en
const fs = require('fs');
const path = require('path');

const venues = [
  {
    vi: {
      topic: 'Bún chả Đắc Kim 8A Hoàng Ngọc Phách Đống Đa',
      question: 'Kể về Bún Chả Đắc Kim cơ sở 3 ở 8A Hoàng Ngọc Phách, phường Láng Hạ, quận Đống Đa: chuỗi bún chả lâu đời nhất phốcổ, Michelin Bib Gourmand 2023, giá 30.000-70.000 VND, mở 09:00-21:00.',
      answer:
        'Bún Chả Đắc Kim là một trong những quán bún chả lâu đời và nổi tiếng bậc nhất Hà Nội, có cơ sở 3 tại số 8A phố Hoàng Ngọc Phách, phường Láng Hạ, quận Đống Đa. Chuỗi Đắc Kim được vinh danh trong danh sách Bib Gourmand của Michelin Guide 2023 — đây là một trong những quán bún chả hiếm hoi đạt chuẩn Michelin tại Việt Nam. Công thức gia truyền: chả viên nướng than hoa, thịt lợn tươi xay nhuyễn với mỡ, ướp nước mắm tỏi tiêu đường, nướng vàng ruộm bên ngoài và mềm ngọt bên trong; chả miếng thái dày ướp mặt ngọt nướng săn; bún tươi rối; rau sống tươi xà lách, húng láng, kinh giới, tía tô; nước chấm pha chuẩn vị cân bằng chua–ngọt–mặn–cay với đu đủ xanh và cà rốt bào sợi. Giá tham khảo 30.000–70.000 VND/suất. Cơ sở 3 Hoàng Ngọc Phách rộng rãi, mở cửa 09:00–21:00 hằng ngày, phục vụ cả dân địa phương và khách quốc tế tìm kiếm trải nghiệm bún chả chuẩn Michelin giữa lòng Đống Đa.',
      keywords: 'bún chả đắc kim, đắc kim láng hạ, bún chả michelin, michelin bib gourmand 2023, 8a hoàng ngọc phách, đống đa, bun cha dac kim, hanoi michelin bun cha, dac kim dong da',
      sources:
        'https://www.vietnamairlines.com/kh/vi/plan-book/travel/travel-guide/an-sang-ha-noi,https://mytour.vn/vi/blog/xep-hang/top-quan-bun-cha-ngon-o-ha-noi.html,https://pasgo.vn/blog/dia-chi-15-quan-bun-cha-ngon-ha-noi-dong-khach-nhat-tai-moi-quan-5253'
    },
    en: {
      topic: 'Bún chả Đắc Kim 8A Hoàng Ngọc Phách Đống Đa',
      question: 'Tell me about Bún Chả Đắc Kim branch 3 at 8A Hoàng Ngọc Phách, Láng Hạ Ward, Đống Đa District: oldest bún chả chain in Hà Nội, Michelin Bib Gourmand 2023, 30,000–70,000 VND, daily 09:00–21:00.',
      answer:
        'Bún Chả Đắc Kim is one of Hà Nội\'s oldest and most celebrated grilled-pork-noodle brands, with branch 3 at 8A Hoàng Ngọc Phách Street, Láng Hạ Ward, Đống Đa District. The Đắc Kim chain was recognised in the Michelin Guide 2023 Bib Gourmand list — one of the few bún chả addresses to earn the Michelin distinction in Việt Nam. Family recipe: hand-minced pork patties marinated with fish sauce, garlic, pepper and sugar over real charcoal, golden outside and juicy inside; thick-cut pork belly slices marinated and grilled until caramelised; fresh rice vermicelli; abundant herbs including lettuce, Vietnamese mint, basil and perilla; and a signature sweet-sour dipping broth balanced with shredded green papaya and pickled carrot. Reference price 30,000–70,000 VND per portion. The Hoàng Ngọc Phách branch is roomy, open daily 09:00–21:00, and serves both neighbourhood regulars and international visitors looking for a Michelin-grade bún chả experience in Đống Đa.',
      keywords: 'bun cha dac kim, dac kim lang ha, michelin bun cha hanoi, michelin bib gourmand 2023, 8a hoang ngoc phach, dong da, hanoi michelin bun cha, dac kim branch 3, bib gourmand vietnam',
      sources:
        'https://www.vietnamairlines.com/kh/vi/plan-book/travel/travel-guide/an-sang-ha-noi,https://mytour.vn/vi/blog/xep-hang/top-quan-bun-cha-ngon-o-ha-noi.html,https://pasgo.vn/blog/dia-chi-15-quan-bun-cha-ngon-ha-noi-dong-khach-nhat-tai-moi-quan-5253'
    }
  },
  {
    vi: {
      topic: 'Lươn O Quế 111 Láng Hạ Đống Đa',
      question: 'Kể về Lươn O Quế ở 111 Láng Hạ, phường Đống Đa: quán chuyên các món lươn xứ Nghệ — miến lươn, cháo lươn, súp lươn, giá 30.000-100.000 VND, mở 06:00-14:00 và 17:00-21:00.',
      answer:
        'Lươn O Quế là quán ăn chuyên các món lươn kiểu Nghệ An nổi tiếng tại Hà Nội, toạ lạc tại số 111 phố Láng Hạ, phường Đống Đa. Quán được các trang vietnamairlines.com, mytour.vn, greensm.com đưa vào danh sách địa chỉ ăn lươn ngon nhất thủ đô. Thực đơn đa dạng gồm miến lươn trộn, miến lươn nước (nước dùng sánh nhẹ dậy mùi nghệ và hành phi đặc trưng, ăn kèm bánh mướt dai hoặc miến dong), cháo lươn, súp lươn, chả lươn, nộm lươn. Điểm chung của các món là thịt lươn được chế biến mềm, không tanh, thấm gia vị đậm đà. Không gian trong nhà nhỏ gọn, sạch sẽ với bàn ghế gỗ thấp kiểu bình dân, đậm chất Nghệ Tĩnh. Giá tham khảo 30.000–100.000 VND/người, mở cửa 06:00–14:00 và 17:00–21:00 hằng ngày. Đây là lựa chọn quen thuộc của cư dân khu Láng Hạ và sinh viên các trường lân cận muốn thưởng thức lươn đúng chất xứ Nghệ giữa lòng Hà Nội.',
      keywords: 'lươn o quế, miến lươn láng hạ, lươn nghệ an hà nội, 111 láng hạ, đống đa, cháo lươn hà nội, luon o que, dong da eel, hanoi eel noodle, nghe an eel hanoi',
      sources:
        'https://www.vietnamairlines.com/kh/vi/plan-book/travel/travel-guide/an-sang-ha-noi,https://mytour.vn/vi/blog/xep-hang/top-8-quan-mien-luon-ngon-phuong-lang-ha-noi-mytour.html,https://www.greensm.com/vn-vi/news/quan-an-ngon-dong-da'
    },
    en: {
      topic: 'Lươn O Quế 111 Láng Hạ Đống Đa',
      question: 'Tell me about Lươn O Quế at 111 Láng Hạ Street, Đống Đa District: Nghệ An-style eel specialist — miến lươn, cháo lươn, súp lươn, 30,000–100,000 VND, daily 06:00–14:00 and 17:00–21:00.',
      answer:
        'Lươn O Quế is a beloved Hà Nội address specialising in Nghệ An-style eel dishes, located at 111 Láng Hạ Street, Đống Đa District. It is regularly listed by vietnamairlines.com, mytour.vn and greensm.com among the capital\'s best eel restaurants. The menu covers miến lươn trộn (mixed eel-glass-noodle), miến lươn nước (soup eel-glass-noodle with a broth thickened by starch and aromatic with turmeric and fried shallots, served with soft steamed rice rolls or dong-glass noodles), cháo lươn (eel congee), súp lươn (eel soup), chả lươn (eel patty) and nộm lươn (eel salad). The unifying trait: eel cooked soft, never muddy, with flavours that soak deep into the broth. The dining room is compact and clean, fitted with low wooden tables and chairs in plain Nghệ Tĩnh style. Reference price 30,000–100,000 VND per person, open daily 06:00–14:00 and 17:00–21:00. It is a regular haunt for residents around Láng Hạ and students from nearby universities who want authentic central-Vietnamese eel cooking in Hà Nội.',
      keywords: 'luon o que, mien luon lang ha, nghe an eel hanoi, 111 lang ha, dong da, chao luon, eel noodle hanoi, central vietnamese eel, dong da eel restaurant, eel soup hanoi',
      sources:
        'https://www.vietnamairlines.com/kh/vi/plan-book/travel/travel-guide/an-sang-ha-noi,https://mytour.vn/vi/blog/xep-hang/top-8-quan-mien-luon-ngon-phuong-lang-ha-noi-mytour.html,https://www.greensm.com/vn-vi/news/quan-an-ngon-dong-da'
    }
  },
  {
    vi: {
      topic: 'Bún riêu Bông 61 Chùa Láng Đống Đa',
      question: 'Kể về Bún Riêu Bông ở 61 Chùa Láng, phường Láng Thượng, quận Đống Đa: quán bún riêu cua nổi tiếng phố Chùa Láng, nước dùng ngọt thanh, giá bình dân, mở 06:30-22:00.',
      answer:
        'Bún Riêu Bông là quán bún riêu cua nổi tiếng trên phố Chùa Láng, toạ lạc tại số 61 phố Chùa Láng, phường Láng Thượng, quận Đống Đa — khu vực tập trung nhiều quán ăn ngon và sinh viên các trường Đại học Ngoại Thương, Học viện Ngoại Giao. Quán được foody.vn và các trang ẩm thực đánh giá cao với điểm nhấn là nước dùng ngọt thanh từ xương cua và tôm khô, nấu với cà chua tươi, đậu rán, chả cua, rau muống chẻ. Bún tươi sợi nhỏ, ăn kèm rau sống và mắm tôm. Quán có không gian bình dân, sạch sẽ, phục vụ nhanh, đông khách vào giờ trưa và chiều tối. Mở cửa 06:30–22:00 hằng ngày. Đây là địa chỉ quen thuộc của sinh viên và dân văn phòng khu Láng Thượng – Chùa Láng, là một trong những quán bún riêu cua được yêu thích nhất quận Đống Đa.',
      keywords: 'bún riêu bông, bún riêu cua chùa láng, 61 chùa láng, đống đa, bún riêu hà nội, bun rieu bong, dong da bun rieu, chua lang food, hanoi crab noodle',
      sources:
        'https://www.foody.vn/ha-noi/bun-rieu-bong-61-chua-lang,https://vincom.com.vn/trend/quan-an-ngon-quan-dong-da,https://ipos.vn/quan-an-ngon-khu-chua-lang/'
    },
    en: {
      topic: 'Bún riêu Bông 61 Chùa Láng Đống Đa',
      question: 'Tell me about Bún Riêu Bông at 61 Chùa Láng Street, Láng Thượng Ward, Đống Đa District: famous crab-noodle soup on Chùa Láng, light-sweet broth, affordable, daily 06:30–22:00.',
      answer:
        'Bún Riêu Bông is a well-known crab-noodle shop on Chùa Láng Street, at 61 Chùa Láng Street, Láng Thượng Ward, Đống Đa District — a food-street corridor home to many popular eateries and steps from the Foreign Trade University and the Diplomatic Academy of Việt Nam. The shop is rated highly on foody.vn and local food sites, with the signature being a clean, lightly sweet broth made from crab bones and dried shrimp, simmered with fresh tomato, fried tofu, crab cake and water spinach. Fresh thin rice vermicelli is served with fresh herbs and shrimp paste on the side. The setting is plain but clean, service is fast, and the room fills up at lunch and early dinner. Open daily 06:30–22:00. It is a regular stop for students and office workers around Láng Thượng and Chùa Láng and one of Đống Đa\'s most beloved bún riêu cua addresses.',
      keywords: 'bun rieu bong, chua lang crab noodle, 61 chua lang, dong da, hanoi bun rieu, bun rieu cua, dong da crab noodle, chua lang food street, hanoi must try bun rieu',
      sources:
        'https://www.foody.vn/ha-noi/bun-rieu-bong-61-chua-lang,https://vincom.com.vn/trend/quan-an-ngon-quan-dong-da,https://ipos.vn/quan-an-ngon-khu-chua-lang/'
    }
  },
  {
    vi: {
      topic: 'Bánh cuốn đêm 109 Tôn Đức Thắng Đống Đa',
      question: 'Kể về Bánh cuốn đêm 109 ở cuối ngõ 109 Tôn Đức Thắng, phường Hàng Bột, quận Đống Đa: hàng bánh cuốn đêm hơn 30 năm, mở 21:00-04:00 sáng hôm sau, chả quế và trứng, 25.000-50.000 VND.',
      answer:
        'Bánh cuốn đêm 109 (còn được gọi là Bánh cuốn Cô Lan) là hàng bánh cuốn đêm huyền thoại với hơn 30 năm tuổi đời, nằm cuối ngõ 109 phố Tôn Đức Thắng, phường Hàng Bột, quận Đống Đa. Quán chỉ phục vụ 2 món: bánh cuốn chả quế và bánh cuốn trứng, nhưng chất lượng vượt trội với vỏ bánh mềm mịn, dai nhẹ, nhân thịt lợn xay trộn nấm mộc nhĩ và hành phi, cuốn chặt tay. Ăn kèm chả lụa loại ngon, hành phi thơm và nước mắm chua ngọt pha sẵn trong chén. Quán nằm trong con ngõ nhỏ và tối, không biển hiệu rõ ràng nhưng khách ra vào liên tục từ 21:00 đến 04:00 sáng hôm sau, là điểm hẹn quen thuộc của tài xế công nghệ, sinh viên và cặp đôi đêm khuya. Giá tham khảo 25.000–55.000 VND/suất (một số review ghi 110.000/2 suất). Đây là một trong những quán bánh cuốn đêm nổi tiếng nhất Hà Nội do toplist.vn, vietnamairlines.com, ninhtito.com đề cập.',
      keywords: 'bánh cuốn đêm 109, bánh cuốn tôn đức thắng, bánh cuốn cô lan, ngõ 109 tôn đức thắng, đống đa, bánh cuốn đêm hà nội, banh cuon dem 109, late night banh cuon, hanoi night food',
      sources:
        'https://toplist.vn/top-list/quan-an-ngon-va-chat-luong-tai-duong-ton-duc-thang-quan-dong-da-ha-noi-35371.htm,https://www.vietnamairlines.com/gr/vi/plan-book/travel/travel-guide/an-dem-ha-noi,https://www.ninhtito.com/blog/20-dia-diem-an-dem-nhat-dinh-phai-biet-ha-noi,https://www.youtube.com/watch?v=YK60pnh-zv0'
    },
    en: {
      topic: 'Bánh cuốn đêm 109 Tôn Đức Thắng Đống Đa',
      question: 'Tell me about Bánh cuốn đêm 109 at the end of alley 109 Tôn Đức Thắng, Hàng Bột Ward, Đống Đa District: legendary 30+ year late-night steamed rice-roll stand, open 21:00–04:00, chả quế and egg fillings, 25,000–55,000 VND.',
      answer:
        'Bánh cuốn đêm 109 (also known as Bánh cuốn Cô Lan) is a legendary late-night steamed rice-roll stand with more than 30 years of history, tucked at the very end of alley 109 Tôn Đức Thắng, Hàng Bột Ward, Đống Đa District. The stall keeps a deliberately tiny menu — just two options, bánh cuốn chả quế (with cinnamon-pork patty) and bánh cuốn trứng (with egg) — but executes them exceptionally well: paper-thin rice sheets that stay soft and slightly chewy, minced-pork filling with wood-ear mushrooms and fried shallots, and a house sweet-sour dipping sauce. The stand sits in a dark, narrow alley with no signage, yet customers stream in from 21:00 to 04:00 every night — a familiar haunt for ride-hailing drivers, students and couples winding down the day. Reference price 25,000–55,000 VND per portion (one review noted 110,000 VND for two). It is regularly featured by toplist.vn, vietnamairlines.com and ninhtito.com as one of Hà Nội\'s most cherished late-night bánh cuốn addresses.',
      keywords: 'banh cuon dem 109, ton duc thang banh cuon, banh cuon co lan, alley 109 ton duc thang, dong da, late night banh cuon hanoi, hanoi steamed rice roll night, late night food hanoi, banh cuon night stand',
      sources:
        'https://toplist.vn/top-list/quan-an-ngon-va-chat-luong-tai-duong-ton-duc-thang-quan-dong-da-ha-noi-35371.htm,https://www.vietnamairlines.com/gr/vi/plan-book/travel/travel-guide/an-dem-ha-noi,https://www.ninhtito.com/blog/20-dia-diem-an-dem-nhat-dinh-phai-biet-ha-noi,https://www.youtube.com/watch?v=YK60pnh-zv0'
    }
  },
  {
    vi: {
      topic: 'Bún cá chấm Bà Tâm 80 Láng Hạ Đống Đa',
      question: 'Kể về Bún cá chấm Bà Tâm ở 80 Láng Hạ, quận Đống Đa: quán bún cá chấm đông khách khu Láng Hạ, cá lóc chiên giòn chấm mắm, giá 35.000-70.000 VND, mở 06:00-14:00 và 17:00-21:00.',
      answer:
        'Bún cá chấm Bà Tâm là quán bún cá chấm nổi tiếng tại khu vực Láng Hạ, toạ lạc tại số 80 đường Láng Hạ, phường Đống Đa. Quán thu hút thực khách không chỉ bởi món bún cá ngon đặc trưng mà còn bởi không gian quán luôn sạch sẽ, thoáng đãng, có quạt và điều hoà đầy đủ. Đặc trưng: cá lóc (cá quả) phi-lê chiên giòn vàng ruộm, xếp lên đĩa, thực khách tự gắp chấm vào chén nước mắm cá đặc biệt pha từ mắm cá thu, ớt, chanh, tỏi, đường, gừng. Bún tươi sợi nhỏ ăn kèm rau muống chẻ, rau sống, dưa leo. Nước dùng riêng để chan thêm hoặc ăn riêng. Giá tham khảo 35.000–70.000 VND/suất. Mở cửa 06:00–14:00 và 17:00–21:00 hằng ngày. Quán được vincom.com.vn đánh giá cao và nằm trong top các quán ăn ngon nhất đường Láng Hạ, quận Đống Đa.',
      keywords: 'bún cá chấm bà tâm, bún cá láng hạ, 80 láng hạ, đống đa, bún cá hà nội, bún cá chấm, bun ca cham ba tam, dong da bun ca, snakehead fish noodle hanoi',
      sources:
        'https://vincom.com.vn/trend/quan-an-ngon-quan-dong-da,https://www.greensm.com/vn-vi/news/quan-an-ngon-dong-da,https://www.foody.vn/ha-noi/bun-rieu-bong-61-chua-lang'
    },
    en: {
      topic: 'Bún cá chấm Bà Tâm 80 Láng Hạ Đống Đa',
      question: 'Tell me about Bún cá chấm Bà Tâm at 80 Láng Hạ Street, Đống Đa District: popular deep-fried snakehead fish noodle on Láng Hạ, fish dipped in special fish-sauce broth, 35,000–70,000 VND, daily 06:00–14:00 and 17:00–21:00.',
      answer:
        'Bún cá chấm Bà Tâm is a well-loved deep-fried snakehead-fish noodle shop on the Láng Hạ corridor, located at 80 Láng Hạ Street, Đống Đa District. It attracts diners not just for its signature dish but also for the spotless, airy dining room fitted with fans and air-conditioning. The defining preparation: snakehead fish (cá lóc / cá quả) filleted and deep-fried until golden and crisp, served on a separate plate so diners can dip each piece into the house fish sauce — a blend of fermented fish sauce (mắm cá thu), chili, lime, garlic, sugar and ginger. Thin fresh rice vermicelli is served alongside water spinach, fresh herbs and cucumber, with a clear broth on the side. Reference price 35,000–70,000 VND per portion. Open daily 06:00–14:00 and 17:00–21:00. The shop is rated highly by vincom.com.vn and consistently appears among the best Láng Hạ and Đống Đa addresses for bún cá.',
      keywords: 'bun ca cham ba tam, bun ca lang ha, 80 lang ha, dong da, hanoi bun ca, snakehead fish noodle, dip fish noodle hanoi, dong da bun ca, lang ha food, hanoi must try bun ca',
      sources:
        'https://vincom.com.vn/trend/quan-an-ngon-quan-dong-da,https://www.greensm.com/vn-vi/news/quan-an-ngon-dong-da,https://www.foody.vn/ha-noi/bun-rieu-bong-61-chua-lang'
    }
  },
  {
    vi: {
      topic: 'Miến Lươn Đồng 42 Thái Hà Đống Đa',
      question: 'Kể về Miến Lươn Đồng ở 42 Thái Hà, phường Trung Liệt, quận Đống Đa: quán miến lươn phong phú từ miến nước, miến trộn, miến xào đến chả lươn, giá bình dân, mở 07:00-22:00.',
      answer:
        'Miến Lươn Đồng là quán miến lươn nổi tiếng trên phố Thái Hà, toạ lạc tại số 42 phố Thái Hà, phường Trung Liệt, quận Đống Đa. Quán chuyên phục vụ các món lươn đa dạng và được mytour.vn đánh giá trong nhóm 8 quán miến lươn ngon nhất phường Láng, quận Đống Đa. Thực đơn phong phú gồm miến lươn nước (nước dùng sánh nhẹ, dậy mùi nghệ và hành phi), miến lươn trộn, miến lươn xào, chả lươn, súp lươn, cháo lươn. Lươn được chế biến tươi mỗi ngày, thịt mềm ngọt không tanh, nước dùng thanh và đậm đà. Không gian quán bình dân, sạch sẽ, phù hợp cho bữa trưa và bữa tối gia đình. Giá tham khảo 30.000–80.000 VND/phần. Mở cửa 07:00–22:00 hằng ngày, hotline 024 3537 3185. Đây là lựa chọn quen thuộc của cư dân khu Thái Hà và sinh viên Học viện Ngân hàng, Đại học Y Hà Nội muốn thưởng thức miến lươn chuẩn vị giữa lòng Đống Đa.',
      keywords: 'miến lươn đồng, miến lươn thái hà, 42 thái hà, đống đa, miến lươn hà nội, mien luon dong, eel glass noodle hanoi, dong da eel, thai ha eel noodle, hanoi eel restaurant',
      sources:
        'https://mytour.vn/vi/blog/xep-hang/top-8-quan-mien-luon-ngon-phuong-lang-ha-noi-mytour.html,https://www.greensm.com/vn-vi/news/quan-an-ngon-dong-da,https://vincom.com.vn/trend/quan-an-ngon-quan-dong-da'
    },
    en: {
      topic: 'Miến Lươn Đồng 42 Thái Hà Đống Đa',
      question: 'Tell me about Miến Lươn Đồng at 42 Thái Hà Street, Trung Liệt Ward, Đống Đa District: eel-glass-noodle specialist with miến nước, miến trộn, miến xào and chả lươn, affordable, daily 07:00–22:00.',
      answer:
        'Miến Lươn Đồng is a well-known eel-glass-noodle shop on Thái Hà Street, at 42 Thái Hà, Trung Liệt Ward, Đống Đa District. Specialising in a wide range of eel dishes, it is ranked by mytour.vn among the top eight eel-glass-noodle shops in Láng Ward and Đống Đa District. The menu covers miến lươn nước (eel-glass-noodle soup with a slightly thickened broth fragrant with turmeric and fried shallots), miến lươn trộn (mixed), miến lươn xào (stir-fried), chả lươn (eel patty), súp lươn (eel soup) and cháo lươn (eel congee). Eel is cooked fresh daily — tender, sweet and free of any muddy taste — and the broth is clean yet full-flavoured. The dining room is simple, clean and suited to lunch and dinner with family. Reference price 30,000–80,000 VND per portion. Open daily 07:00–22:00, hotline 024 3537 3185. It is a familiar stop for residents around Thái Hà and for students from the Banking Academy and Hà Nội Medical University who want authentic miến lươn in central Đống Đa.',
      keywords: 'mien luon dong, mien luon thai ha, 42 thai ha, dong da, hanoi eel noodle, mien luon dong da, eel glass noodle hanoi, thai ha food, hanoi eel restaurant, eel specialty hanoi',
      sources:
        'https://mytour.vn/vi/blog/xep-hang/top-8-quan-mien-luon-ngon-phuong-lang-ha-noi-mytour.html,https://www.greensm.com/vn-vi/news/quan-an-ngon-dong-da,https://vincom.com.vn/trend/quan-an-ngon-quan-dong-da'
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
-- V-32.24 -- KB food Dong Da (Hanoi inner-modern + university belt)
-- =============================================================
-- V-32.24 = Đống Đa district comprehensive pass. Đống Đa hosts the
-- modern university belt (Ngoại Thương, Ngoại Giao, Y Hà Nội, Ngân
-- hàng) and student-friendly food streets (Chùa Láng, Tôn Đức Thắng,
-- Láng Hạ, Thái Hà, Hoàng Ngọc Phách, Nguyên Hồng).
--
-- 6 venues × vi+en = 12 rows:
--  1. Bún chả Đắc Kim CS3       (8A Hoàng Ngọc Phách)  Michelin Bib Gourmand 2023
--  2. Lươn O Quế                (111 Láng Hạ)          Nghệ An eel specialist
--  3. Bún riêu Bông             (61 Chùa Láng)         crab-noodle on Chùa Láng
--  4. Bánh cuốn đêm 109          (ngõ 109 Tôn Đức Thắng) legendary late-night stand
--  5. Bún cá chấm Bà Tâm         (80 Láng Hạ)           deep-fried snakehead bun ca
--  6. Miến Lươn Đồng             (42 Thái Hà)           eel-glass-noodle variety
--
-- Skip (already covered, out-of-district, or duplicated):
--   - Bún chả Hương Liên CS2 (covered in V-32.18)
--   - Chả cá Ô Quan Chưởng branch 36 Nguyên Hồng (too close to V-32.19 Chả Cá Lã Vọng)
--   - Bánh cuốn Bà Hoành 66 Tô Hiến Thành (Hai Bà Trưng, not Đống Đa)
--   - Xôi xéo Oanh Oanh (Thành Công ward = Ba Đình, not Đống Đa)
--
-- Sources (tier 2):
--   - vietnamairlines.com, mytour.vn, pasgo.vn, vincom.com.vn
--   - foody.vn, greensm.com, ipos.vn
--   - toplist.vn, ninhtito.com
--
-- Run:
--   docker exec -i vitale_db psql -U postgres -d vitale_db \\
--     -v ON_ERROR_STOP=1 -f /tmp/insert_kb_v024.sql

BEGIN;

DELETE FROM hanoi_knowledge
WHERE category = 'food'
  AND topic IN (
    'Bún chả Đắc Kim 8A Hoàng Ngọc Phách Đống Đa',
    'Lươn O Quế 111 Láng Hạ Đống Đa',
    'Bún riêu Bông 61 Chùa Láng Đống Đa',
    'Bánh cuốn đêm 109 Tôn Đức Thắng Đống Đa',
    'Bún cá chấm Bà Tâm 80 Láng Hạ Đống Đa',
    'Miến Lươn Đồng 42 Thái Hà Đống Đa'
  );

`;

const sql = header + rows.join('\n\n') + '\n\nCOMMIT;\n';

const outPath = path.join(__dirname, 'insert_kb_v024.sql');
fs.writeFileSync(outPath, sql, { encoding: 'utf8' });
console.log(`Wrote ${outPath} (${sql.length} chars, ${rows.length} INSERTs)`);