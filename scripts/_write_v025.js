// scripts/_write_v025.js — V-32.25 Michelin Bib Gourmand complete 6 venues × vi+en
const fs = require('fs');
const path = require('path');

const venues = [
  {
    vi: {
      topic: 'Phở Gà Nguyệt 5B Phủ Doãn Hoàn Kiếm',
      question: 'Kể về Phở Gà Nguyệt ở 5B Phủ Doãn, phường Hoàn Kiếm: phở gà Michelin Bib Gourmand 2023+2024+2025, thành lập 1987, mở 06:30–00:00, hotline 0919 106 192.',
      answer:
        'Phở Gà Nguyệt tọa lạc tại số 5B phố Phủ Doãn, phường Hoàn Kiếm, là một trong những quán phở gà nổi tiếng nhất Hà Nội, được vinh danh liên tiếp trong danh sách Bib Gourmand của Michelin Guide 2023, 2024 và 2025. Quán thành lập từ năm 1987 bởi bà Nguyệt, chuyên phục vụ phở gà ta thả với nước dùng trong vắt, ngọt thanh từ xương gà và gừng nướng, thịt gà xé hoặc gà chặt miếng, bánh phởi tươi sợi nhỏ kiểu Hà Nội truyền thống. Điểm đặc biệt là quán chỉ phục vụ một món duy nhất (phở gà), đảm bảo chất lượng đồng nhất qua gần 40 năm. Không gian quán nhỏ gọn, giản dị với bàn ghế thấp kiểu truyền thống, đông khách vào buổi sáng và tối. Mở cửa 06:30–00:00 hằng ngày (một số ngày lễ đóng cửa), hotline +84 91 910 6192. Đây là lựa chọn hàng đầu cho du khách quốc tế và người Hà Nội muốn thưởng thức phở gà đạt chuẩn Michelin giữa trung tâm phố cổ.',
      keywords: 'phở gà nguyệt, 5b phủ doãn, phở gà michelin, michelin bib gourmand 2023, michelin bib gourmand 2024, michelin bib gourmand 2025, hoàn kiếm, pho ga nguyet, michelin pho ga, hanoi pho ga michelin',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/pho-ga-nguyet,https://vietnamtourism.gov.vn/post/63234,https://vnexpress.net/michelin-trao-sao-cho-9-nha-hang-viet-nam-4894994-p2.html'
    },
    en: {
      topic: 'Phở Gà Nguyệt 5B Phủ Doãn Hoàn Kiếm',
      question: 'Tell me about Phở Gà Nguyệt at 5B Phủ Doãn Street, Hoàn Kiếm Ward: Michelin Bib Gourmand 2023+2024+2025 chicken phở, founded 1987, daily 06:30–00:00, hotline +84 91 910 6192.',
      answer:
        'Phở Gà Nguyệt sits at 5B Phủ Doãn Street, Hoàn Kiếm Ward, and is among Hà Nội\'s most celebrated chicken-phở addresses, recognised in the Michelin Guide\'s Bib Gourmand list for 2023, 2024 and 2025. The shop was founded in 1987 by Mrs Nguyệt and specialises in a single dish — Hà Nội-style chicken phở with crystal-clear broth sweetened from chicken bones and roasted ginger, hand-shredded or chopped chicken, and fresh thin rice noodles. The shop\'s discipline is doing one thing exceptionally well for nearly 40 years. The dining room is small and traditional with low wooden stools, and stays busy morning and night. Open daily 06:30–00:00 (closed some holidays), hotline +84 91 910 6192. It is the top pick for international visitors and Hà Nội diners who want Michelin-grade phở gà in the heart of the Old Quarter.',
      keywords: 'pho ga nguyet, 5b phu doan, chicken pho michelin, michelin bib gourmand 2023, michelin bib gourmand 2024, michelin bib gourmand 2025, hoan kiem, michelin pho ga, hanoi chicken pho michelin',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/pho-ga-nguyet,https://vietnamtourism.gov.vn/post/63234,https://vnexpress.net/michelin-trao-sao-cho-9-nha-hang-viet-nam-4894994-p2.html'
    }
  },
  {
    vi: {
      topic: 'Phở Khôi Hói 50 Hàng Vải Hoàn Kiếm',
      question: 'Kể về Phở Khôi Hói ở 50 Hàng Vải, phường Hàng Bồ, Hoàn Kiếm: phở bò Michelin Bib Gourmand 2024+2025 mới, bò chín tái, nước dùng trong, mở 06:00-21:00.',
      answer:
        'Phở Khôi Hói là quán phở bò gia đình nổi tiếng tại phố cổ Hà Nội, đặt tại số 50 phố Hàng Vải, phường Hàng Bồ, quận Hoàn Kiếm, được vinh danh trong danh sách Bib Gourmand của Michelin Guide 2024 và 2025. Quán mở cửa từ 06:00–21:00 hằng ngày, phục vụ chủ yếu vào bữa sáng và bữa trưa, thường hết hàng vào khoảng 14:00–15:00 chiều. Đặc trưng: nước dùng trong vắt từ xương bò ninh nhiều giờ, thảo mộc (gừng nướng, hành nướng, quế, hồi, thảo quả), vị ngọt thanh đậm đà. Bánh phở tươi sợi nhỏ kiểu Hà Nội, thịt bò chín tái hoặc chín, gầu, gân. Đặc biệt: quán chỉ phục vụ một món (phở bò), chất lượng đồng nhất, không nhận đặt bàn, xếp hàng trên vỉa hè là chuyện thường. Giá tham khảo 35.000–60.000 VND/suất. Đây là địa chỉ được Michelin Guide vinh danh với đánh giá "phở bò chuẩn vị Hà Nội truyền thống, nước dùng trong, thịt bò mềm".',
      keywords: 'phở khôi hói, 50 hàng vải, hàng bồ, hoàn kiếm, phở bò michelin, michelin bib gourmand 2024, michelin bib gourmand 2025, pho khoi hoi, beef pho hanoi michelin',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/pho-khoi-hoi,https://vietnamtourism.gov.vn/post/63234,https://flavorsofhanoi.com/bib-gourmand-restaurants-in-hanoi/'
    },
    en: {
      topic: 'Phở Khôi Hói 50 Hàng Vải Hoàn Kiếm',
      question: 'Tell me about Phở Khôi Hói at 50 Hàng Vải Street, Hàng Bồ Ward, Hoàn Kiếm District: beef phở Michelin Bib Gourmand 2024+2025, rare-cooked beef, clear broth, daily 06:00–21:00.',
      answer:
        'Phở Khôi Hói is a long-running family beef-phở shop in Hà Nội\'s Old Quarter, at 50 Hàng Vải Street, Hàng Bồ Ward, Hoàn Kiếm District, recognised in the Michelin Guide\'s Bib Gourmand list for 2024 and 2025. The shop opens 06:00–21:00 daily, serving mostly breakfast and lunch — typically sold out by 14:00–15:00. Defining traits: a crystal-clear broth simmered for many hours from beef bones with ginger, scorched onion, cinnamon, star anise and cardamom, finished with the gentle sweetness Hà Nội phở is known for. Fresh thin rice noodles, rare-cooked beef brisket, fatty beef and tendon are the standard cuts. The shop commits to a single dish (beef phở), executes it consistently and does not take reservations — joining the sidewalk queue is part of the ritual. Reference price 35,000–60,000 VND per portion. The Michelin citation praises "the traditional Hà Nội-style phở with clear broth and tender beef".',
      keywords: 'pho khoi hoi, 50 hang vai, hang bo, hoan kiem, beef pho michelin, michelin bib gourmand 2024, michelin bib gourmand 2025, beef pho hanoi michelin, michelin selected pho',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/pho-khoi-hoi,https://vietnamtourism.gov.vn/post/63234,https://flavorsofhanoi.com/bib-gourmand-restaurants-in-hanoi/'
    }
  },
  {
    vi: {
      topic: 'Phở Bò Lâm 48 Hàng Vải Hoàn Kiếm',
      question: 'Kể về Phở Bò Lâm ở 48 Hàng Vải, phường Hàng Bồ, quận Hoàn Kiếm: phở bò Michelin Bib Gourmand 2025 mới, beef heel muscle đặc trưng, mở 05:30-10:00 sáng, bán tới khi hết hàng.',
      answer:
        'Phở Bò Lâm là quán phở bò gia đình lâu đời tại phố cổ, toạ lạc tại số 48 phố Hàng Vải, phường Hàng Bồ, quận Hoàn Kiếm — chỉ cách Phở Khôi Hói 2 số nhà. Đây là một trong 5 quán mới được bổ sung vào danh sách Bib Gourmand Michelin Guide 2025 tại Hà Nội. Đặc trưng: nước dùng trong, ngọt thanh từ xương bò ninh nhiều giờ; beef heel muscle (gân gót) là phần thịt signature với thịt mềm và gân gelatinous chew đặc biệt; bánh phở tươi sợi nhỏ kiểu Hà Nội truyền thống (giống phở Bát Đàn). Mở cửa rất sớm từ 05:30–10:00 sáng hằng ngày, thường hết hàng khi phần thịt trong ngày bán hết. Quán chỉ phục vụ phở bò, không nhận đặt bàn, không dành cho người ăn chay. Giá tham khảo 35.000–60.000 VND/suất, thêm trứng gà hoặc quẩy giòn tuỳ chọn. Michelin Guide mô tả là "phở bò chuẩn vị Hà Nội truyền thống, không gian quán sạch sẽ".',
      keywords: 'phở bò lâm, 48 hàng vải, hàng bồ, hoàn kiếm, phở bò michelin, michelin bib gourmand 2025 mới, pho bo lam, beef pho hanoi michelin new 2025, beef heel muscle hanoi',
      sources:
        'https://guide.michelin.com/vn/en/article/dining-out/michelin-street-food-in-hanoi,https://www.enprimeurclub.com/restaurants/ph-b-lm-hanoi-restaurant,https://flavorsofhanoi.com/bib-gourmand-restaurants-in-hanoi/,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Phở Bò Lâm 48 Hàng Vải Hoàn Kiếm',
      question: 'Tell me about Phở Bò Lâm at 48 Hàng Vải Street, Hàng Bồ Ward, Hoàn Kiếm District: beef phở Michelin Bib Gourmand 2025 NEW, signature beef heel muscle, breakfast only 05:30–10:00, sold out by midmorning.',
      answer:
        'Phở Bò Lâm is a long-running family beef-phở shop in the Old Quarter, at 48 Hàng Vải Street, Hàng Bồ Ward, Hoàn Kiếm District — two doors down from Phở Khôi Hói. It is one of the five addresses newly added to the Michelin Guide Bib Gourmand 2025 list in Hà Nội. Defining traits: clear, sweet beef-bone broth simmered over many hours; a signature cut of beef heel muscle with tender meat and gelatinous tendon that gives a pleasant bite; fresh thin Hà Nội-style rice noodles (the same style as Phở Bát Đàn). The shop opens very early at 05:30–10:00 daily, regularly selling out when the day\'s cuts are gone. Single-dish focus (beef phở only), no reservations, not suitable for vegetarians. Reference price 35,000–60,000 VND per portion, with optional golden egg yolk or crisp fried dough sticks (quẩy). The Michelin citation describes it as "traditional Hà Nội beef phở with clear broth and a clean setting".',
      keywords: 'pho bo lam, 48 hang vai, hang bo, hoan kiem, beef pho michelin, michelin bib gourmand 2025 new, beef heel muscle hanoi, beef pho hanoi michelin new 2025, hanoi breakfast pho',
      sources:
        'https://guide.michelin.com/vn/en/article/dining-out/michelin-street-food-in-hanoi,https://www.enprimeurclub.com/restaurants/ph-b-lm-hanoi-restaurant,https://flavorsofhanoi.com/bib-gourmand-restaurants-in-hanoi/,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: 'Mậu Dịch Số 37 136G Trấn Vũ Ba Đình',
      question: 'Kể về Mậu Dịch Số 37 ở 136G Trấn Vũ, phường Trúc Bạch, quận Ba Đình: nhà hàng Việt Michelin Bib Gourmand 2025 mới, không gian hoài cổ thời bao cấp, được New York Times và NHK Nhật Bản đưa tin, mở 09:00-22:30.',
      answer:
        'Mậu Dịch Số 37 là nhà hàng Việt Nam nổi tiếng với không gian tái hiện chân thực thời bao cấp Việt Nam, toạ lạc tại số 136G phố Trấn Vũ, phường Trúc Bạch, quận Ba Đình (một số bản đồ ghi 37 Nam Trang — cùng khu vực), bên bờ Hồ Trúc Bạch. Quán là một trong 5 cơ sở mới được bổ sung vào danh sách Bib Gourmand Michelin Guide 2025 tại Hà Nội. Không gian quán trang trí đậm chất hoài cổ với bàn ghế gỗ đơn sơ, tủ chạn cũ kỹ, phích nước Rạng Đông, bát đĩa sứt mẻ, các vật dụng gia đình Việt Nam thập niên 1970–1980. Thực đơn gồm các món Việt truyền thống Bắc Bộ: chả giò Hà Nội, cá lăng chiên, cơm cháy kho cá, nem rán, canh chua. Quán đã được New York Times (Mỹ) và NHK (Nhật Bản) đưa tin là điểm đến ẩm thực đặc sắc. Hotline 024 3715 4336, mở cửa 09:00–22:30 hằng ngày. Đây là điểm hẹn của thực khách phương xa, khách nước ngoài và người Hà Nội lớn tuổi muốn tìm về ký ức một thời.',
      keywords: 'mậu dịch số 37, 136g trấn vũ, trúc bạch, ba đình, michelin bib gourmand 2025 mới, nhà hàng việt bao cấp, hồ trúc bạch, mau dich so 37, hanoi vintage vietnamese, bib gourmand new 2025',
      sources:
        'https://guide.michelin.com/mo/en/ha-noi/ha-noi_2974158/restaurant/mau-dich-so-37,https://eva.vn/di-dau-xem-gi/5-nha-hang-ha-noi-gia-phai-chang-lan-dau-xuat-hien-o-michelin-c40a636704.html,https://vnexpress.net/5-quan-michelin-ngon-gia-phai-chang-moi-o-ha-noi-4894717.html,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Mậu Dịch Số 37 136G Trấn Vũ Ba Đình',
      question: 'Tell me about Mậu Dịch Số 37 at 136G Trấn Vũ Street, Trúc Bạch Ward, Ba Đình District: Vietnamese restaurant Michelin Bib Gourmand 2025 NEW, vintage subsidy-era ambience, featured by New York Times and NHK, daily 09:00–22:30.',
      answer:
        'Mậu Dịch Số 37 is a celebrated Vietnamese restaurant themed around the 1970s–1980s subsidy era, located at 136G Trấn Vũ Street, Trúc Bạch Ward, Ba Đình District (some listings also note 37 Nam Trang — same block), by Trúc Bạch Lake. The restaurant is one of the five new Bib Gourmand additions in the Michelin Guide 2025 list for Hà Nội. The interior faithfully recreates the old subsidy-era feel with plain wooden tables, vintage cabinets, Rạng Đông vacuum flasks, chipped enamel crockery and household objects from 1970s–1980s Việt Nam. The menu centres on traditional Northern Vietnamese dishes: Hà Nội spring rolls, deep-fried hemibagrus catfish, burnt rice with beef stew (cơm cháy kho cá), fried nem and sour soups. The restaurant has been featured by the New York Times (US) and NHK (Japan) as a distinctive Hà Nội food destination. Hotline 024 3715 4336, open daily 09:00–22:30. It is a popular stop for international travellers, food media and Hà Nội residents of a certain age looking to revisit memories of the past.',
      keywords: 'mau dich so 37, 136g tran vu, truc bach, ba dinh, michelin bib gourmand 2025 new, vintage vietnamese restaurant, truc bach lake, hanoi subsidy era restaurant, bib gourmand new 2025, hanoi heritage restaurant',
      sources:
        'https://guide.michelin.com/mo/en/ha-noi/ha-noi_2974158/restaurant/mau-dich-so-37,https://eva.vn/di-dau-xem-gi/5-nha-hang-ha-noi-gia-phai-chang-lan-dau-xuat-hien-o-michelin-c40a636704.html,https://vnexpress.net/5-quan-michelin-ngon-gia-phai-chang-moi-o-ha-noi-4894717.html,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: 'Miến Lươn Chân Cầm 1 Chân Cầm Hoàn Kiếm',
      question: 'Kể về Miến Lươn Chân Cầm ở 1 phố Chân Cầm, phường Hàng Trống, quận Hoàn Kiếm: miến lươn Michelin Bib Gourmand 2025 mới, gần 40 năm tuổi, lươn chiên giòn giòn, miến kho hoặc nước, mở tới khi hết lươn.',
      answer:
        'Miến Lươn Chân Cầm là quán miến lươn hơn 40 năm tuổi được Michelin vinh danh trong Bib Gourmand 2025 (mới) — đây là quán miến lươn thứ hai ở Hà Nội nhận vinh danh này, sau Miến Lươn Đông Thịnh. Quán toạ lạc tại số 1 phố Chân Cầm, phường Hàng Trống, quận Hoàn Kiếm, khởi đầu từ một gánh hàng rong trên phố Hàng Trống, sau đó mở cửa hàng mặt phố rộng chừng 10 m², nay đã có không gian ngồi rộng rãi hơn. Đặc trưng: lương đồng tươi sống chiên giòn rụm, ăn kèm miến dong hoặc bún, nước dùng ngọt thanh nấu từ xương lươn và tôm khô, hành phi thơm. Hai phiên bản chính: miến lươn kho (trộn khô với lương chiên giòn, hành phi, kèm bát nước dùng riêng) và miến lươn nước (chan nước dùng). Quán đóng cửa khi hết lươn trong ngày, thường trước 13:00. Giá tham khảo 50.000–80.000 VND/suất. Michelin Guide mô tả là "viên ngọc quý giữa phố cổ Hà Nội".',
      keywords: 'miến lươn chân cầm, 1 chân cầm, hàng trống, hoàn kiếm, michelin bib gourmand 2025 mới, miến lươn hà nội, mien luon chan cam, hanoi eel glass noodle michelin, bib gourmand new 2025',
      sources:
        'https://vietnamtourism.gov.vn/post/63234,https://vnexpress.net/5-quan-michelin-ngon-gia-phai-chang-moi-o-ha-noi-4894717.html,https://eva.vn/di-dau-xem-gi/5-nha-hang-ha-noi-gia-phai-chang-lan-dau-xuat-hien-o-michelin-c40a636704.html,https://tablejourney.com/vietnam/hanoi/restaurants/mau-dich-so-37/'
    },
    en: {
      topic: 'Miến Lươn Chân Cầm 1 Chân Cầm Hoàn Kiếm',
      question: 'Tell me about Miến Lươn Chân Cầm at 1 Chân Cầm Street, Hàng Trống Ward, Hoàn Kiếm District: eel-glass-noodle Michelin Bib Gourmand 2025 NEW, nearly 40 years old, crisp-fried river eel, miến kho or miến nước, closes when eel runs out.',
      answer:
        'Miến Lươn Chân Cầm is a 40-plus-year-old eel-glass-noodle shop honoured by Michelin in Bib Gourmand 2025 (new) — the second miến lươn shop in Hà Nội to receive the distinction, after Miến Lươn Đông Thịnh. The shop sits at 1 Chân Cầm Street, Hàng Trống Ward, Hoàn Kiếm District, having started as a roaming street cart on Hàng Trống Street before settling into a small storefront and later expanding into a larger dining space. Defining traits: river eel deep-fried until shatteringly crisp, served with dong-glass-noodles or rice vermicelli in a clear sweet broth made from eel bones and dried shrimp, finished with golden fried shallots. Two signature versions: miến lươn kho (dry mixed with crispy eel and fried shallots, broth served separately) and miến lươn nước (broth poured over). The shop closes when the day\'s eel is sold out, typically before 13:00. Reference price 50,000–80,000 VND per portion. The Michelin citation calls it "a precious gem in the heart of the Old Quarter".',
      keywords: 'mien luon chan cam, 1 chan cam, hang trong, hoan kiem, michelin bib gourmand 2025 new, hanoi eel glass noodle, hanoi miến lươn, bib gourmand new 2025, eel noodle michelin, hanoi old quarter eel',
      sources:
        'https://vietnamtourism.gov.vn/post/63234,https://vnexpress.net/5-quan-michelin-ngon-gia-phai-chang-moi-o-ha-noi-4894717.html,https://eva.vn/di-dau-xem-gi/5-nha-hang-ha-noi-gia-phai-chang-lan-dau-xuat-hien-o-michelin-c40a636704.html,https://tablejourney.com/vietnam/hanoi/restaurants/mau-dich-so-37/'
    }
  },
  {
    vi: {
      topic: 'Ưu Đàm Chay 55 Nguyễn Du Hai Bà Trưng',
      question: 'Kể về Ưu Đàm Chay ở 55 Nguyễn Du, quận Hai Bà Trưng: nhà hàng chay Phật giáo Michelin Bib Gourmand 2025 mới, thực đơn chay truyền thống sáng tạo, không gian trà thanh tịnh.',
      answer:
        'Ưu Đàm Chay (còn gọi là Ưu Đàm) là nhà hàng chay theo tinh thần Phật giáo nổi tiếng bậc nhất Hà Nội, toạ lạc tại số 55 phố Nguyễn Du, quận Hai Bà Trưng — gần Nhà hát Lớn, trong khu vực Phố Tây lịch sử. Quán là một trong 5 cơ sở mới được Michelin bổ sung vào Bib Gourmand 2025 (theo một số nguồn, Ưu Đàm đã được nâng lên 1 Sao Michelin trong danh sách 9 nhà hàng 1 sao 2025). Đặc trưng: thực đơn chay đa dạng hàng chục món theo phong cách ẩm thực chay truyền thống Việt Nam kết hợp sáng tạo hiện đại — cơm chiên Dương Châu chay, phở chay, bún chả chay, lẩu chay, gỏi cuốn chay, chè chay các loại. Nguyên liệu chế biến từ rau củ, đậu phụ, nấm, các loại hạt, không sử dụng thịt cá. Không gian quán thanh tịnh, yên bình với khu trà thư phòng, thích hợp cho bữa ăn gia đình, tiệc chay, ngày rằm, lễ Phật đản. Giá tham khảo 80.000–200.000 VND/người. Đây là địa chỉ ẩm thực chay uy tín và được vinh danh quốc tế.',
      keywords: 'ưu đàm chay, 55 nguyễn du, hai bà trưng, nhà hàng chay phật giáo, michelin bib gourmand 2025 mới, ưu đàm michelin, vegetarian hanoi michelin, uu dam chay, hanoi vegetarian restaurant',
      sources:
        'https://vietnamtourism.gov.vn/post/63234,https://vnexpress.net/5-quan-michelin-ngon-gia-phai-chang-moi-o-ha-noi-4894717.html,https://eva.vn/di-dau-xem-gi/5-nha-hang-ha-noi-gia-phai-chang-lan-dau-xuat-hien-o-michelin-c40a636704.html,https://tablejourney.com/vietnam/hanoi/restaurants/mau-dich-so-37/'
    },
    en: {
      topic: 'Ưu Đàm Chay 55 Nguyễn Du Hai Bà Trưng',
      question: 'Tell me about Ưu Đàm Chay at 55 Nguyễn Du Street, Hai Bà Trưng District: Buddhist vegetarian Vietnamese Michelin Bib Gourmand 2025 NEW, traditional-meets-modern vegetarian menu, serene tea-house setting.',
      answer:
        'Ưu Đàm Chay (also known simply as Ưu Đàm) is one of Hà Nội\'s best-known Buddhist vegetarian restaurants, at 55 Nguyễn Du Street, Hai Bà Trưng District — near the Hanoi Opera House in the historic French Quarter area. It is one of the five new addresses added to the Michelin Guide Bib Gourmand 2025 (some sources also credit Ưu Đàm as a 2025 One MICHELIN Star in the nine one-star Hà Nội roster). Defining traits: a broad vegetarian menu that fuses traditional Vietnamese vegetarian cooking with modern creativity — vegetarian fried rice, vegetarian phở, vegetarian bún chả, hotpot, fresh rolls and a wide range of sweet soups and puddings. Dishes are built from vegetables, tofu, mushrooms, grains and nuts, with no meat or fish. The setting is calm and contemplative, with a tea lounge that suits family meals, vegetarian gatherings, lunar-month occasions and Buddhist holidays. Reference price 80,000–200,000 VND per person. It is a trusted, internationally-recognised destination for vegetarian Vietnamese cuisine.',
      keywords: 'uu dam chay, 55 nguyen du, hai ba trung, buddhist vegetarian vietnamese, michelin bib gourmand 2025 new, vegetarian hanoi michelin, hanoi vegetarian restaurant, uu dam michelin, vegetarian pho hanoi',
      sources:
        'https://vietnamtourism.gov.vn/post/63234,https://vnexpress.net/5-quan-michelin-ngon-gia-phai-chang-moi-o-ha-noi-4894717.html,https://eva.vn/di-dau-xem-gi/5-nha-hang-ha-noi-gia-phai-chang-lan-dau-xuat-hien-o-michelin-c40a636704.html,https://tablejourney.com/vietnam/hanoi/restaurants/mau-dich-so-37/'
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
-- V-32.25 -- KB food Michelin Bib Gourmand complete (Hà Nội 2024+2025)
-- =============================================================
-- V-32.25 = Michelin-tier venues comprehensive pass. Sources tier 1:
--   - guide.michelin.com (official Michelin Guide)
--   - vietnamtourism.gov.vn (Cục Du lịch Quốc gia VN)
--   - vnexpress.net, eva.vn (Vietnam news media)
--   - flavorsofhanoi.com, tablejourney.com (food guides)
--
-- 6 venues × vi+en = 12 rows:
--  1. Phở Gà Nguyệt        (5B Phủ Doãn, Hoàn Kiếm)        Bib Gourmand 2023+2024+2025
--  2. Phở Khôi Hói         (50 Hàng Vải, Hoàn Kiếm)        Bib Gourmand 2024+2025
--  3. Phở Bò Lâm           (48 Hàng Vải, Hoàn Kiếm)        Bib Gourmand 2025 NEW
--  4. Mậu Dịch Số 37       (136G Trấn Vũ, Ba Đình)         Bib Gourmand 2025 NEW
--  5. Miến Lươn Chân Cầm  (1 Chân Cầm, Hoàn Kiếm)         Bib Gourmand 2025 NEW
--  6. Ưu Đàm Chay          (55 Nguyễn Du, Hai Bà Trưng)    Bib Gourmand 2025 NEW
--
-- Skip (already covered in earlier rounds):
--   - Bún Chả Đắc Kim (V-32.24), Bún chả Ta (V-32.18), Highway 4 (V-32.22)
--   - Phở Bát Đàn (V-32.19), Phở 10 Lý Quốc Sư (close to Phở Bát Đàn area)
--   - Phở Gia Truyền (49 Bát Đàn — same as V-32.19 Phở Bát Đàn)
--   - Chả Cá Thăng Long 6B Đường Thành (V-32.19 Chả Cá Lã Vọng area)
--   - Le Beaulieu Sofitel Metropole (V-32.22)
--   - Bánh Cuốn Bà Xuân (V-32.23), Bánh Cuốn Bà Hoành (Hai Bà Trưng — out)
--
-- Deferred (one-day coverage):
--   - Hibana by Koki, T.U.N.G Dining, Hà Thành Mansion (1-star / upscale)
--   - Sol Kitchen & Bar, Hanoi Garden, Le Beaulieu already covered
--   - Mr Bảy Miền Tây, Luk Lak, Habakuk (Bib Gourmand — can be added later)
--
-- Run:
--   docker exec -i vitale_db psql -U postgres -d vitale_db \\
--     -v ON_ERROR_STOP=1 -f /tmp/insert_kb_v025.sql

BEGIN;

DELETE FROM hanoi_knowledge
WHERE category = 'food'
  AND topic IN (
    'Phở Gà Nguyệt 5B Phủ Doãn Hoàn Kiếm',
    'Phở Khôi Hói 50 Hàng Vải Hoàn Kiếm',
    'Phở Bò Lâm 48 Hàng Vải Hoàn Kiếm',
    'Mậu Dịch Số 37 136G Trấn Vũ Ba Đình',
    'Miến Lươn Chân Cầm 1 Chân Cầm Hoàn Kiếm',
    'Ưu Đàm Chay 55 Nguyễn Du Hai Bà Trưng'
  );

`;

const sql = header + rows.join('\n\n') + '\n\nCOMMIT;\n';

const outPath = path.join(__dirname, 'insert_kb_v025.sql');
fs.writeFileSync(outPath, sql, { encoding: 'utf8' });
console.log(`Wrote ${outPath} (${sql.length} chars, ${rows.length} INSERTs)`);