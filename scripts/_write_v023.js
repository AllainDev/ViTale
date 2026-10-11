// scripts/_write_v023.js — V-32.23 Ba Đình 6 venues × vi+en
const fs = require('fs');
const path = require('path');

const venues = [
  {
    vi: {
      topic: 'Phở cuốn Hương Mai 25 Ngũ Xã Ba Đình',
      question: 'Kể về Phở cuốn Hương Mai ở 25 Ngũ Xã, phường Trúc Bạch, quận Ba Đình: địa chỉ phở cuốn lâu năm nhất phố Ngũ Xã, menu phong phú, giá 30.000–45.000 VND, mở 09:00–22:00.',
      answer:
        'Phở cuốn Hương Mai là một trong những quán phở cuốn lâu năm và nổi tiếng nhất phố Ngũ Xã, đặt tại số 25 (và 27) đường Ngũ Xã, phường Trúc Bạch, quận Ba Đình, ngay bán đảo nhỏ giữa Hồ Tây và Hồ Trúc Bạch. Quán được các trang ẩm thực uy tín như vinwonders.com, bachhoaxanh.com, tripi.vn, foody.vn xếp vào top đầu phở cuốn Hà Nội. Công thức gia truyền: bánh phở cuốn được tráng mỏng tại chỗ, nhân thịt bò xay hoặc thịt bò thăn, cuốn chặt tay, ăn kèm nước mắm chua ngọt pha gia truyền. Mỗi cuốn dày vừa miệng, không quá dai, đầy đặn thịt. Ngoài phở cuốn, quán còn phục vụ phở chiên phồng, phở xào, phở trộn, chả ngan nướng và tôm om miến (một số cơ sở). Giá tham khảo 30.000–45.000 VND/suất, không gian quán thoáng, sạch sẽ với cả khu vực trong nhà và ngoài trời. Mở cửa 09:00–22:00 hằng ngày, hotline 0949 224 068, website phocuon.vn. Đây là lựa chọn quen thuộc của cả dân địa phương lẫn khách du lịch muốn thưởng thức phở cuốn chuẩn vị Hà Nội.',
      keywords: 'phở cuốn hương mai, phở cuốn ngũ xã, 25 ngũ xã, ba đình, phở cuốn trúc bạch, phở chiên phồng, hanoi pho cuon, ngũ xã food street, hồ tây ăn gì',
      sources:
        'https://mytour.vn/vi/blog/bai-viet/i-class-text-center-top-6-quan-pho-cuon-ngon-nhat-quan-ba-dinh-ha-noi-i.html,https://www.bachhoaxanh.com/kinh-nghiem-hay/kham-pha-36-quan-an-ngon-quan-ba-dinh-ngon-nuc-tieng-1465116,https://vinwonders.com/vi/wonderpedia/news/pho-cuon-ha-noi/,https://tripi.vn/blog/vi/kinh-nghiem-hay/kham-pha-28-quan-an-vat-noi-tieng-tai-quan-ba-dinh-duoc-nguoi-dan-noi-day-yeu-men-tripi'
    },
    en: {
      topic: 'Phở cuốn Hương Mai 25 Ngũ Xã Ba Đình',
      question: 'Tell me about Phở cuốn Hương Mai at 25 Ngũ Xã Street, Trúc Bạch Ward, Ba Đình District: longest-running phở cuốn shop on Ngũ Xã peninsula, full menu, 30,000–45,000 VND, daily 09:00–22:00.',
      answer:
        'Phở cuốn Hương Mai is one of the oldest and best-known phở cuốn (steamed rice-roll) shops on Ngũ Xã Street, located at number 25 (also 27) Ngũ Xã, Trúc Bạch Ward, Ba Đình District, on the small peninsula between West Lake and Trúc Bạch Lake. The shop is regularly ranked by vinwonders.com, bachhoaxanh.com, tripi.vn and foody.vn among Hà Nội\'s top phở cuốn addresses. Family-recipe method: rice sheets steamed thin in-house, filled with minced beef or beef tenderloin, rolled tight, served with the house sweet-sour fish sauce dipping broth. Each roll is thick enough to feel filling yet not rubbery, generously stuffed. Beyond phở cuốn, the menu covers phở chiên phồng (crispy fried phở), phở xào (stir-fried), phở trộn (mixed phở), grilled duck pâté and — at some branches — tôm om miến (shrimp-glass noodle stew). Reference price 30,000–45,000 VND per portion, the dining room is airy and clean with both indoor and outdoor seating. Open daily 09:00–22:00, hotline 0949 224 068, website phocuon.vn. The address is the familiar pick for both neighbourhood regulars and international visitors who want authentic Hà Nội phở cuốn.',
      keywords: 'pho cuon huong mai, ngu xa pho cuon, 25 ngu xa, ba dinh, truc bach pho cuon, pho chien phong, hanoi pho cuon, ngu xa food peninsula, west lake pho cuon',
      sources:
        'https://mytour.vn/vi/blog/bai-viet/i-class-text-center-top-6-quan-pho-cuon-ngon-nhat-quan-ba-dinh-ha-noi-i.html,https://www.bachhoaxanh.com/kinh-nghiem-hay/kham-pha-36-quan-an-ngon-quan-ba-dinh-ngon-nuc-tieng-1465116,https://vinwonders.com/vi/wonderpedia/news/pho-cuon-ha-noi/,https://tripi.vn/blog/vi/kinh-nghiem-hay/kham-pha-28-quan-an-vat-noi-tieng-tai-quan-ba-dinh-duoc-nguoi-dan-noi-day-yeu-men-tripi'
    }
  },
  {
    vi: {
      topic: 'Phở cuốn Hưng Bền 118 Trấn Vũ Ba Đình',
      question: 'Kể về Phở cuốn Hưng Bền ở 118 Trấn Vũ, phường Trúc Bạch, quận Ba Đình: phở cuốn cuốn chặt tay, phở chiên phồng đặc trưng, không gian thoáng đãng, giá 60.000–100.000 VND, mở 09:00–23:00.',
      answer:
        'Phở cuốn Hưng Bền tọa lạc tại số 118 phố Trấn Vũ, phường Trúc Bạch, quận Ba Đình (một số nguồn liệt kê thêm cơ sở 33 Ngũ Xã), là một trong những địa chỉ phở cuốn được yêu thích nhất khu vực Hồ Tây và quận Ba Đình. Thương hiệu Hưng Bền được vinwonders.com, bachhoaxanh.com, foody.vn, mytour.vn đánh giá cao với điểm nhấn là phở cuốn cuốn chặt tay, nhân thịt bò đầy đặn ăn kèm nước chấm đậm đà, cùng với 2 món phở chiên phồng và phở chiên trứng rất được ưa chuộng. Quán có không gian thoáng đãng cả trong nhà và ngoài trời, bàn ghế sạch sẽ, phù hợp cho gia đình và nhóm bạn. Giá tham khảo 60.000–100.000 VND/suất (cao hơn mặt bằng chung phở cuốn nhưng phản ánh chất lượng và phần ăn). Mở cửa 09:00–23:00 hằng ngày, hotline 0916 764 141 và 0968 797 210. Đây là điểm hẹn quen thuộc của dân địa phương phường Trúc Bạch, Liễu Giai và du khách quốc tế muốn trải nghiệm phở cuốn — một biến thể đặc trưng của Hà Nội mà ít nơi nào có.',
      keywords: 'phở cuốn hưng bền, phở cuốn trấn vũ, 118 trấn vũ, ba đình, phở chiên phồng, phở chiên trứng, hưng bền ngũ xã, pho cuon hung ben, hanoi pho cuon upscale',
      sources:
        'https://mytour.vn/vi/blog/bai-viet/i-class-text-center-top-6-quan-pho-cuon-ngon-nhat-quan-ba-dinh-ha-noi-i.html,https://vinwonders.com/vi/wonderpedia/news/pho-cuon-ha-noi/,https://www.bachhoaxanh.com/kinh-nghiem-hay/kham-pha-36-quan-an-ngon-quan-ba-dinh-ngon-nuc-tieng-1465116,https://www.foody.vn/ha-noi/hashtag/pho-cuon-1305'
    },
    en: {
      topic: 'Phở cuốn Hưng Bền 118 Trấn Vũ Ba Đình',
      question: 'Tell me about Phở cuốn Hưng Bền at 118 Trấn Vũ Street, Trúc Bạch Ward, Ba Đình District: tightly rolled phở cuốn, signature crispy fried phở, airy setting, 60,000–100,000 VND, daily 09:00–23:00.',
      answer:
        'Phở cuốn Hưng Bền sits at 118 Trấn Vũ Street, Trúc Bạch Ward, Ba Đình District (with some sources also listing a 33 Ngũ Xã branch), and is among the most beloved phở cuốn addresses around West Lake and in Ba Đình. The brand is regularly praised by vinwonders.com, bachhoaxanh.com, foody.vn and mytour.vn for its tightly hand-rolled phở cuốn with generous beef filling and an assertive dipping sauce, alongside two signature stir-fried phở dishes — phở chiên phồng and phở chiên trứng — that keep regulars coming back. The space is airy with both indoor and outdoor seating, clean tables and a setting that suits families and small groups. Reference price 60,000–100,000 VND per portion — higher than the phở-cuốn average, reflecting quality and portion size. Open daily 09:00–23:00, hotline 0916 764 141 and 0968 797 210. The address is a familiar meeting point for residents of Trúc Bạch and Liễu Giai wards and for international visitors keen to try phở cuốn, a uniquely Hà Nội take on rice noodles.',
      keywords: 'pho cuon hung ben, tran vu pho cuon, 118 tran vu, ba dinh, pho chien phong, pho chien trung, hung ben ngu xa, hanoi pho cuon signature, west lake pho cuon',
      sources:
        'https://mytour.vn/vi/blog/bai-viet/i-class-text-center-top-6-quan-pho-cuon-ngon-nhat-quan-ba-dinh-ha-noi-i.html,https://vinwonders.com/vi/wonderpedia/news/pho-cuon-ha-noi/,https://www.bachhoaxanh.com/kinh-nghiem-hay/kham-pha-36-quan-an-ngon-quan-ba-dinh-ngon-nuc-tieng-1465116,https://www.foody.vn/ha-noi/hashtag/pho-cuon-1305'
    }
  },
  {
    vi: {
      topic: 'Bánh cốm Nguyên Ninh 11 Hàng Than Ba Đình',
      question: 'Kể về Bánh cốm Nguyên Ninh ở 11 Hàng Than, phường Nguyễn Trung Trực, quận Ba Đình: thương hiệu bánh cốm Hà Nội gia truyền, cốm làng Vòng chính gốc, bánh cốm 6.000-8.000 VND/chiếc, mở cả tuần.',
      answer:
        'Bánh cốm Nguyên Ninh là thương hiệu bánh cốm và cốm làng Vòng nổi tiếng bậc nhất Hà Nội, toạ lạc tại số 11 phố Hàng Than, phường Nguyễn Trung Trực, quận Ba Đình — con phố cổ nằm giữa Hồ Hoàn Kiếm và Hồ Trúc Bạch, gần Lăng Chủ tịch Hồ Chí Minh. Cửa hàng được thành lập từ nhiều thập kỷ trước, chuyên cung cấp các sản phẩm từ cốm làng Vòng chính gốc (làng Vòng, Cầu Giấy): cốm tươi (320.000 VND/kg), cốm khô (280.000 VND/kg), bánh cốm nhân đậu xanh vàng (6.000 VND/chiếc loại nhỏ, 8.000 VND/chiếc loại lớn), chả cốm (180.000 VND/kg) và cốm sấy khô các loại. Đặc trưng: từng hạt lúa nếp non được chọn lọc kỹ càng từ giống nếp thơm và mẩy nhất, thành phẩm được bọc trong lá sen tươi xanh thơm ngát tỉ mỉ. Đây là quà tặng đặc trưng mùa thu Hà Nội được du khách trong và ngoài nước yêu thích. Cửa hàng mở cả tuần, hotline 0867 591 069, website banhcomnguyenninh.com.vn. Đây là điểm đến kinh điển trên hành trình thưởng thức đặc sản Hà Nội.',
      keywords: 'bánh cốm nguyên ninh, cốm làng vòng, 11 hàng than, ba đình, đặc sản mùa thu hà nội, bánh cốm đậu xanh, com lang vong, hanoi autumn specialty, banh com nguyen ninh',
      sources:
        'https://www.vietnamplus.vn/diem-danh-nhung-dia-chi-mua-com-chuan-vi-truyen-thong-tai-ha-noi-post820683.vnp,https://digiticket.vn/blog/com-lang-vong/,https://mia.vn/cam-nang-du-lich/14-mon-dac-san-ha-noi-khien-ban-say-dam-nen-am-thuc-thu-do-11963,https://toplist.vn/top-list/dia-chi-mua-com-deo-ngon-tai-ha-noi-28963.htm'
    },
    en: {
      topic: 'Bánh cốm Nguyên Ninh 11 Hàng Than Ba Đình',
      question: 'Tell me about Bánh cốm Nguyên Ninh at 11 Hàng Than Street, Nguyễn Trung Trực Ward, Ba Đình District: heritage green-rice cake brand, authentic Làng Vòng cốm, 6,000–8,000 VND per cake, daily.',
      answer:
        'Bánh cốm Nguyên Ninh is one of Hà Nội\'s best-known heritage brands for bánh cốm (green-rice cakes) and cốm làng Vòng, located at 11 Hàng Than Street, Nguyễn Trung Trực Ward, Ba Đình District — an old street running between Hoàn Kiếm Lake and Trúc Bạch Lake, near the Hồ Chí Minh Mausoleum. Founded decades ago, the shop specialises in products from the famous Làng Vòng cốm (from Cầu Giấy District): fresh cốm (320,000 VND/kg), dried cốm (280,000 VND/kg), bánh cốm with mung-bean filling (6,000 VND per small cake, 8,000 VND per large cake), chả cốm (180,000 VND/kg) and assorted dried-cốm packs. The defining craft: every batch of young sticky rice is selected from the most fragrant, plump nếp varieties and the finished product is wrapped, one by one, in fresh green lotus leaves for fragrance. The shop is the classic autumn-in-Hà Nội gift stop for both domestic and international visitors. Open daily, hotline 0867 591 069, website banhcomnguyenninh.com.vn. It is a definitive stop on any tour of Hà Nội\'s most cherished regional specialties.',
      keywords: 'banh com nguyen ninh, com lang vong, 11 hang than, ba dinh, hanoi autumn specialty, mung bean rice cake, com lang vong original, hanoi green rice cake, lotus leaf rice cake',
      sources:
        'https://www.vietnamplus.vn/diem-danh-nhung-dia-chi-mua-com-chuan-vi-truyen-thong-tai-ha-noi-post820683.vnp,https://digiticket.vn/blog/com-lang-vong/,https://mia.vn/cam-nang-du-lich/14-mon-dac-san-ha-noi-khien-ban-say-dam-nen-am-thuc-thu-do-11963,https://toplist.vn/top-list/dia-chi-mua-com-deo-ngon-tai-ha-noi-28963.htm'
    }
  },
  {
    vi: {
      topic: 'Xôi Bàn Thờ 546 La Thành Ba Đình',
      question: 'Kể về Xôi Bàn Thờ ở 546 La Thành, phường Giảng Võ, quận Ba Đình: quán xôi đêm 20 năm mở 24/24, bánh mì sốt vang, xôi thập cẩm, giá 25.000-50.000 VND, chuyên phục vụ khách đêm khuya.',
      answer:
        'Xôi Bàn Thờ là quán xôi đêm nổi tiếng với gần 20 năm hoạt động, toạ lạc tại số 546 đường La Thành, phường Giảng Võ, quận Ba Đình — vị trí đắc địa gần ngã tư La Thành – Giảng Võ và Cát Linh, phục vụ khách đêm khuya và sáng sớm. Quán đặc trưng bởi hàng chục món xôi từ xôi thập cẩm (xôi lạp xưởng, xôi gà xé, xôi xá xíu, xôi sườn cay, xôi chả mực), xôi đỗ xanh, xôi lạc, xôi ngô, đến các món phụ như bánh mì sốt vang, bánh mì pate, giò chả. Bên cạnh đó còn có chả cốm và bánh chưng rán. Giá tham khảo 25.000–50.000 VND/phần. Điểm đặc biệt của Xôi Bàn Thờ là mở cửa 24/24, đông khách nhất vào khuya từ 22:00 đến 03:00 sáng hôm sau, là điểm dừng chân quen thuộc của tài xế công nghệ, sinh viên và người dân văn phòng làm việc muộn. Quán nằm trong danh sách các quán xôi đêm ngon nhất Hà Nội do vietnamairlines.com và greensm.com đề cập.',
      keywords: 'xôi bàn thờ, xôi đêm hà nội, 546 la thành, ba đình, giảng võ, bánh mì sốt vang, xôi thập cẩm, xôi lạp xưởng, xoi ban tho, hanoi night xoi',
      sources:
        'https://www.vietnamairlines.com/us/vi/plan-book/travel/travel-guide/an-dem-ha-noi,https://www.greensm.com/vn-vi/news/quan-an-ngon-ba-dinh,https://vinpearl.com/vi/thuong-thuc-xoi-ha-noi'
    },
    en: {
      topic: 'Xôi Bàn Thờ 546 La Thành Ba Đình',
      question: 'Tell me about Xôi Bàn Thờ at 546 La Thành Street, Giảng Võ Ward, Ba Đình District: 20-year late-night sticky-rice shop open 24/7, bánh mì sốt vang, mixed xôi, 25,000–50,000 VND, caters to late-night diners.',
      answer:
        'Xôi Bàn Thờ is a beloved late-night sticky-rice shop with nearly 20 years of history, located at 546 La Thành Street, Giảng Võ Ward, Ba Đình District — at the La Thành – Giảng Võ – Cát Linh intersection, serving night owls and early-morning commuters. The menu offers a long list of xôi (sticky rice) dishes — mixed xôi with Chinese sausage, shredded chicken, char siu pork, spicy pork rib, fish-cake patty — plus mung-bean xôi, peanut xôi, sweet corn xôi and side items like bánh mì sốt vang (beef stew on baguette), pâté baguette, giò chả (pork rolls) and fried bánh chưng. Reference price 25,000–50,000 VND per portion. What sets Xôi Bàn Thờ apart is its 24/7 opening hours, with peak crowds from 22:00 to 03:00 — the go-to stop for ride-hailing drivers, students and office workers wrapping up late shifts. The shop is consistently listed by vietnamairlines.com and greensm.com among Hà Nội\'s best late-night xôi addresses.',
      keywords: 'xoi ban tho, late night sticky rice hanoi, 546 la thanh, ba dinh, giang vo, banh mi sot vang, mixed xoi, lap xuong xoi, hanoi 24h xoi, sticky rice hanoi',
      sources:
        'https://www.vietnamairlines.com/us/vi/plan-book/travel/travel-guide/an-dem-ha-noi,https://www.greensm.com/vn-vi/news/quan-an-ngon-ba-dinh,https://vinpearl.com/vi/thuong-thuc-xoi-ha-noi'
    }
  },
  {
    vi: {
      topic: 'Bún chả Tuyết 34 Hàng Than Ba Đình',
      question: 'Kể về Bún chả Tuyết ở 34 Hàng Than, phường Nguyễn Trung Trực, quận Ba Đình: quán bún chả Ba Đình nổi tiếng đông khách, luôn hết hàng trước giờ đóng cửa, nước chấm vừa vị, giá bình dân.',
      answer:
        'Bún chả Tuyết là quán bún chả lâu năm nổi tiếng tại quận Ba Đình, toạ lạc tại số 34 phố Hàng Than, phường Nguyễn Trung Trực — con phố cổ nổi tiếng với Bánh cốm Nguyên Ninh và Phủ Toàn Quyền cũ (Bảo tàng Hồ Chí Minh). Đây là quán bún chả "must-try" theo xếp hạng của pasgo.vn và các trang ẩm thực địa phương, nổi tiếng vì luôn đông khách và thường hết hàng trước cả giờ đóng cửa. Công thức: chả viên nướng than hoa, thịt lợn tươi xay nhuyễn với mỡ, nướng vàng ruộm bên ngoài và mềm ngọt bên trong; chả miếng thái dày ướp nước mắm đường tỏi, nướng săn; bún tươi rối; rau sống xà lách, húng láng, kinh giới; nước chấm pha vừa vị cân bằng chua–ngọt–mặn–cay. Quán không gian nhỏ, giản dị, bàn ghế nhựa kê vỉa hè và trong nhà, thường xuyên xếp hàng vào giờ trưa và tối. Không quảng cáo rầm rộ nhưng là địa chỉ tin cậy của cư dân Ba Đình và Hoàn Kiếm. Giá tham khảo 35.000–55.000 VND/suất.',
      keywords: 'bún chả tuyết, bún chả ba đình, 34 hàng than, nguyễn trung trực, bún chả hà nội, bun cha tuyet, bun cha ba dinh, hanoi bun cha, hang than food',
      sources:
        'https://pasgo.vn/blog/dia-chi-15-quan-bun-cha-ngon-ha-noi-dong-khach-nhat-tai-moi-quan-5253,https://mia.vn/cam-nang-du-lich/mach-ban-top-10-quan-bun-cha-ha-noi-ngon-tru-danh-dat-ha-thanh-2696'
    },
    en: {
      topic: 'Bún chả Tuyết 34 Hàng Than Ba Đình',
      question: 'Tell me about Bún chả Tuyết at 34 Hàng Than Street, Nguyễn Trung Trực Ward, Ba Đình District: beloved bun cha shop often sold out before closing, balanced dipping broth, affordable prices.',
      answer:
        'Bún chả Tuyết is a long-running grilled-pork-noodle shop in Ba Đình District, located at 34 Hàng Than Street, Nguyễn Trung Trực Ward — the same historic street that hosts Bánh cốm Nguyên Ninh and the former Governor\'s Palace (now the Hồ Chí Minh Museum). It is listed by pasgo.vn and other local guides as a must-try bún chả spot, regularly packed and frequently sold out well before closing. The recipe: hand-minced pork patties grilled over real charcoal with a touch of pork fat, golden outside and juicy inside; thick-cut pork belly slices marinated in fish sauce, sugar and garlic, grilled until caramelised; fresh rice vermicelli; herbs like lettuce, Vietnamese mint and basil; and a dipping broth balanced across sour, sweet, salty and spicy. The space is modest with plastic stools partly on the sidewalk, and queues form at lunch and dinner. Despite the low-key façade, it is a trusted address for residents of Ba Đình and Hoàn Kiếm. Reference price 35,000–55,000 VND per portion.',
      keywords: 'bun cha tuyet, bun cha ba dinh, 34 hang than, nguyen trung truc, hanoi bun cha, grilled pork noodle hanoi, hang than street food, ba dinh bun cha, hanoi must try bun cha',
      sources:
        'https://pasgo.vn/blog/dia-chi-15-quan-bun-cha-ngon-ha-noi-dong-khach-nhat-tai-moi-quan-5253,https://mia.vn/cam-nang-du-lich/mach-ban-top-10-quan-bun-cha-ha-noi-ngon-tru-danh-dat-ha-thanh-2696'
    }
  },
  {
    vi: {
      topic: 'Bánh cuốn Bà Xuân Hoè Nhai Ba Đình',
      question: 'Kể về Bánh cuốn Bà Xuân ở Dốc Hoè Nhai, phường Trúc Bạch, quận Ba Đình: quán bánh cuốn lâu đời từ 1988, mỏng tráng tay, nhân thịt nấm, nước mắm chua ngọt pha chuẩn, giá 25.000-50.000 VND, mở 15:30-23:30.',
      answer:
        'Bánh cuốn Bà Xuân là quán bánh cuốn lâu đời và nổi tiếng tại quận Ba Đình, nằm ở khu vực Dốc Hoè Nhai (đầu đường Hoè Nhai rẽ vào phố Trúc Bạch), phường Trúc Bạch, quận Ba Đình — gần Hồ Tây, đường Thanh Niên và Phủ Tây Hồ. Quán được thành lập từ năm 1988 bởi bà Xuân và gia đình, trải qua hơn 35 năm vẫn giữ nguyên công thức truyền thống: bánh tráng mỏng tráng tay ngay tại chỗ bằng nồi hơi nước sôi, nhân thịt lợn xay trộn nấm mèo, mộc nhĩ, hành phi thơm, cuốn chặt tay, cắt khúc vừa ăn. Nước chấm pha chuẩn vị chua–ngọt với nước mắm ngon, đường, chanh, tỏi ớt, hành tây thái mỏng. Ăn kèm chả lụa và giò tai. Mở cửa từ 15:30–23:30 hằng ngày, giá tham khảo 25.000–50.000 VND/suất, đông khách nhất vào khung 18:00–21:00 tối. Đây là địa chỉ được vinpearl.com, vietnamairlines.com, greensm.com đưa vào danh sách quán bánh cuốn nổi tiếng Hà Nội.',
      keywords: 'bánh cuốn bà xuân, bánh cuốn hoè nhai, trúc bạch ba đình, bánh cuốn hà nội, bánh cuốn lâu đời, banh cuon ba xuan, hanoi steamed rice roll, hanoi banh cuon, hanoi 1988 banh cuon',
      sources:
        'https://www.vietnamairlines.com/us/vi/plan-book/travel/travel-guide/an-dem-ha-noi,https://vinwonders.com/vi/wonderpedia/news/banh-cuon-ha-noi/,https://zalopay.vn/mon-ngon-mien-bac-4944,https://www.greensm.com/vn-vi/news/quan-an-ngon-ba-dinh'
    },
    en: {
      topic: 'Bánh cuốn Bà Xuân Hoè Nhai Ba Đình',
      question: 'Tell me about Bánh cuốn Bà Xuân at Dốc Hoè Nhai, Trúc Bạch Ward, Ba Đình District: heritage steamed rice-roll shop since 1988, hand-stretched thin sheets, pork-mushroom filling, classic sweet-sour fish sauce, 25,000–50,000 VND, daily 15:30–23:30.',
      answer:
        'Bánh cuốn Bà Xuân is a heritage steamed rice-roll shop in Ba Đình District, located at the top of Dốc Hoè Nhai (entrance to Trúc Bạch Street), Trúc Bạch Ward, Ba Đình — close to West Lake, Thanh Niên Street and the Phủ Tây Hồ temple. Founded in 1988 by Mrs Xuân and her family, the shop has kept its traditional recipe for more than 35 years: thin rice sheets stretched by hand over a steaming cloth, filled with minced pork mixed with wood-ear mushrooms, straw mushrooms and fried shallots, rolled tight and cut into bite-sized pieces. The signature dipping sauce balances sweet and sour with quality fish sauce, sugar, lime, garlic, chili and thin-sliced red onion. Served with chả lụa and giò tai (pork and ear pâté). Open daily 15:30–23:30, reference price 25,000–50,000 VND per portion, with peak crowds from 18:00 to 21:00. The shop is regularly featured by vinpearl.com, vietnamairlines.com and greensm.com as one of Hà Nội\'s best steamed rice-roll addresses.',
      keywords: 'banh cuon ba xuan, hoe nhai banh cuon, truc bach ba dinh, hanoi steamed rice roll, heritage banh cuon, hand stretched rice sheet, pork mushroom filling, hanoi banh cuon 1988, hanoi must eat',
      sources:
        'https://www.vietnamairlines.com/us/vi/plan-book/travel/travel-guide/an-dem-ha-noi,https://vinwonders.com/vi/wonderpedia/news/banh-cuon-ha-noi/,https://zalopay.vn/mon-ngon-mien-bac-4944,https://www.greensm.com/vn-vi/news/quan-an-ngon-ba-dinh'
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
-- V-32.23 -- KB food Ba Dinh (Hanoi political + Ngũ Xã + Hoè Nhai)
-- =============================================================
-- V-32.23 = Ba Đình district comprehensive pass. Ba Đình hosts the
-- political heart (Lăng Bác, Phủ Toàn Quyền cũ, Quốc Hội) plus the
-- Ngũ Xã pho-cuon peninsula between Hồ Tây and Hồ Trúc Bạch.
--
-- 6 venues × vi+en = 12 rows:
--  1. Phở cuốn Hương Mai      (25 Ngũ Xã)         longest-running Ngũ Xã pho cuon
--  2. Phở cuốn Hưng Bền       (118 Trấn Vũ)       tightly rolled + pho chien phong
--  3. Bánh cốm Nguyên Ninh    (11 Hàng Than)      heritage cốm Làng Vòng brand
--  4. Xôi Bàn Thờ             (546 La Thành)      20-year late-night xoi 24/7
--  5. Bún chả Tuyết           (34 Hàng Than)      sold-out-before-closing bun cha
--  6. Bánh cuốn Bà Xuân       (Dốc Hoè Nhai)      since 1988 hand-stretched rice rolls
--
-- Skip (already covered, out-of-district, or duplicated):
--   - Phở cuốn 31 Ngũ Xã (similar cluster — kept Hương Mai as representative)
--   - Phở Gà Liên 16A Ngọc Hà (specialty pho ga, but less iconic than pho cuon)
--   - Bún chả Hương Liên CS2 (Chợ Dừa boundary — listed in CS1 V-32.18)
--   - Xôi Bự 75 Đào Tấn (chain — kept Bàn Thờ as heritage pick)
--
-- Sources (tier 2, no Wikipedia vi/en for individual shops):
--   - vinwonders.com, bachhoaxanh.com, mytour.vn, tripi.vn, foody.vn
--   - vietnamplus.vn, digiticket.vn, mia.vn, toplist.vn
--   - vietnamairlines.com, greensm.com, vinpearl.com
--   - pasgo.vn, zalopay.vn
--
-- Run:
--   docker exec -i vitale_db psql -U postgres -d vitale_db \\
--     -v ON_ERROR_STOP=1 -f /tmp/insert_kb_v023.sql

BEGIN;

DELETE FROM hanoi_knowledge
WHERE category = 'food'
  AND topic IN (
    'Phở cuốn Hương Mai 25 Ngũ Xã Ba Đình',
    'Phở cuốn Hưng Bền 118 Trấn Vũ Ba Đình',
    'Bánh cốm Nguyên Ninh 11 Hàng Than Ba Đình',
    'Xôi Bàn Thờ 546 La Thành Ba Đình',
    'Bún chả Tuyết 34 Hàng Than Ba Đình',
    'Bánh cuốn Bà Xuân Hoè Nhai Ba Đình'
  );

`;

const sql = header + rows.join('\n\n') + '\n\nCOMMIT;\n';

const outPath = path.join(__dirname, 'insert_kb_v023.sql');
fs.writeFileSync(outPath, sql, { encoding: 'utf8' });
console.log(`Wrote ${outPath} (${sql.length} chars, ${rows.length} INSERTs)`);