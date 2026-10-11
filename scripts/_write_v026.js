// scripts/_write_v026.js — V-32.26 Michelin deferred round 1
const fs = require('fs');
const path = require('path');

const venues = [
  {
    vi: {
      topic: 'Hibana by Koki 11 Lê Phụng Hiểu Hoàn Kiếm',
      question: 'Kể về Hibana by Koki ở B1F Capella Hanoi, 11 Lê Phụng Hiểu, Hoàn Kiếm: nhà hàng teppanyaki Nhật 1 Sao Michelin, đầu bếp Koki, không gian sang trọng dưới lòng đất khách sạn Capella.',
      answer:
        'Hibana by Koki là nhà hàng teppanyaki Nhật Bản được vinh danh 1 Sao Michelin từ năm 2023 và giữ vững danh hiệu qua 2024 + 2025, toạ lạc tại tầng hầm B1 của khách sạn boutique Capella Hanoi, số 11 phố Lê Phụng Hiểu, phường Hoàn Kiếm. Khách sạn Capella Hanoi nằm trong tòa nhà opera cũ thời Pháp thuộc, gần Nhà hát Lớn Hà Nội. Nhà hàng do đầu bếp người Nhật Koki — bậc thầy teppanyaki với hơn 30 năm kinh nghiệm — phụ trách, phục vụ các món teppanyaki cao cấp với nguyên liệu nhập khẩu trực tiếp từ Nhật Bản: bò Wagyu A5, hải sản tươi sống, rau củ theo mùa. Không gian nhà hàng thiết kế sang trọng theo phong cách Nhật – Pháp, quầy teppanyaki trung tâm với 10 chỗ ngồi, mỗi tối phục vụ tối đa 20 khách. Giá tham khảo set menu 3.500.000–6.000.000 VND/người. Đây là địa chỉ ẩm thực Nhật Bản đẳng cấp nhất Hà Nội, được Michelin Guide mô tả là "nghệ thuật ẩm thực Nhật giữa lòng Hà Nội".',
      keywords: 'hibana by koki, capella hanoi, lê phụng hiểu, teppanyaki michelin 1 sao, michelin hanoi japanese, hibana koki 1 sao, michelin hanoi 1 star, japanese teppanyaki hanoi',
      sources:
        'https://guide.michelin.com/jp/en/ha-noi/ha-noi_2974158/restaurant/hibana-by-koki,https://livingnomads.com/2026/03/best-restaurants-in-hanoi/,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Hibana by Koki 11 Lê Phụng Hiểu Hoàn Kiếm',
      question: 'Tell me about Hibana by Koki at B1F Capella Hanoi, 11 Lê Phụng Hiểu Street, Hoàn Kiếm Ward: Japanese teppanyaki restaurant with One MICHELIN Star, chef Koki, refined basement setting inside the Capella hotel.',
      answer:
        'Hibana by Koki is a Japanese teppanyaki restaurant honoured with One MICHELIN Star since 2023 and holding the distinction through 2024 and 2025, located on the B1 basement level of the Capella Hanoi boutique hotel at 11 Lê Phụng Hiểu Street, Hoàn Kiếm Ward. The Capella sits in the former French-colonial opera building near the Hanoi Opera House. The restaurant is run by Japanese chef Koki — a master teppanyaki chef with more than 30 years of experience — and serves refined teppanyaki courses built around ingredients imported directly from Japan: A5 Wagyu beef, fresh seasonal seafood, market vegetables. The dining room blends Japanese and French colonial style, with a central teppanyaki counter seating just ten guests per service and a maximum of twenty covers per evening. Reference tasting menu 3,500,000–6,000,000 VND per person. It is the most upscale Japanese restaurant in Hà Nội, described by the Michelin Guide as "the art of Japanese cuisine in the heart of Hà Nội".',
      keywords: 'hibana by koki, capella hanoi, le phung hieu, teppanyaki michelin 1 star, michelin hanoi japanese, hibana koki one star, japanese teppanyaki hanoi, michelin star hanoi 2025',
      sources:
        'https://guide.michelin.com/jp/en/ha-noi/ha-noi_2974158/restaurant/hibana-by-koki,https://livingnomads.com/2026/03/best-restaurants-in-hanoi/,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: 'T.U.N.G Dining 2C Quang Trung Hoàn Kiếm',
      question: 'Kể về T.U.N.G Dining ở 2C Quang Trung, phường Tràng Tiền, Hoàn Kiếm: nhà hàng contemporary Âu Michelin Selected, đầu bếp Việt, mở thứ 3-CN 18:00-23:00, thứ 2 nghỉ.',
      answer:
        'T.U.N.G Dining là nhà hàng contemporary châu Âu được vinh danh trong danh sách Michelin Selected tại Hà Nội qua các năm 2023, 2024 và 2025, toạ lạc tại số 2C phố Quang Trung, phường Tràng Tiền, quận Hoàn Kiếm — con phố yên tĩnh nối liền khu vực Nhà hát Lớn với Hồ Hoàn Kiếm. Nhà hàng do đầu bếp Việt Nam tài năng điều hành, thực đơn kết hợp kỹ thuật Âu–Á đương đại với nguyên liệu địa phương và nhập khẩu, thay đổi theo mùa. Các món signature bao gồm cá hồi áp chảo với sốt miso, thịt cừu với rau củ mùa, chè hạt sen với dâu tây, bánh mì Việt đương đại. Không gian nhà hàng nhỏ, ấm cúng với khoảng 20 chỗ ngồi, thiết kế tối giản kiểu Bắc Âu, ánh sáng vàng nhạt. Mở cửa từ thứ 3 đến chủ nhật, 18:00–23:00 (thứ 2 đóng cửa), hotline 0859 933 970. Giá tham khảo set menu 1.500.000–3.000.000 VND/người. Đây là điểm đến cho thực khách tìm kiếm trải nghiệm fine dining nhưng vẫn gắn với Việt Nam.',
      keywords: 'T.U.N.G dining, 2C Quang Trung, Tràng Tiền, Hoàn Kiếm, nhà hàng contemporary châu Âu, michelin selected, vietnamese contemporary, hanoi fine dining, tung dining michelin',
      sources:
        'https://guide.michelin.com/dk/en/ha-noi/ha-noi_2974158/restaurant/t-u-n-g-dining,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'T.U.N.G Dining 2C Quang Trung Hoàn Kiếm',
      question: 'Tell me about T.U.N.G Dining at 2C Quang Trung Street, Tràng Tiền Ward, Hoàn Kiếm District: European contemporary Michelin Selected, Vietnamese chef, Tue–Sun 18:00–23:00, closed Monday.',
      answer:
        'T.U.N.G Dining is a European contemporary restaurant honoured in the Michelin Selected list for Hà Nội across 2023, 2024 and 2025, located at 2C Quang Trung Street, Trúc Bạch Ward (sometimes listed as Tràng Tiền Ward), Hoàn Kiếm District — a quiet street connecting the Hanoi Opera House area with Hoàn Kiếm Lake. The restaurant is run by a talented Vietnamese chef whose menu fuses contemporary European technique with local and imported ingredients, changing seasonally. Signature dishes include pan-seared salmon with miso glaze, lamb with seasonal vegetables, lotus-seed pudding with strawberry, and modern interpretations of Vietnamese bread. The dining room is small and warm, seating about twenty, designed in minimalist Nordic style with soft amber lighting. Open Tuesday through Sunday 18:00–23:00 (closed Monday), hotline +84 859 933 970. Reference tasting menu 1,500,000–3,000,000 VND per person. It is a destination for diners who want a fine-dining experience with a clear Việt Nam connection.',
      keywords: 'T.U.N.G dining, 2C quang trung, truc bach, hoan kiem, european contemporary, michelin selected, vietnamese contemporary, hanoi fine dining, tung dining michelin, contemporary european hanoi',
      sources:
        'https://guide.michelin.com/dk/en/ha-noi/ha-noi_2974158/restaurant/t-u-n-g-dining,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: 'Hà Thành Mansion 14 Ngô Văn Sở Hoàn Kiếm',
      question: 'Kể về Hà Thành Mansion ở 14 Ngô Văn Sở, phường Cửa Nam, Hoàn Kiếm: nhà hàng Michelin 1 Sao 2025 mới, biệt thự Pháp 100 tuổi, 3 tầng thiết kế nghệ thuật, mở 10:00-14:00 và 17:00-22:00.',
      answer:
        'Hà Thành Mansion là nhà hàng fine dining nằm trong biệt thự Pháp 100 tuổi, được vinh danh trong danh sách 1 Sao Michelin 2025 (mới) — một trong 9 nhà hàng 1 sao của Hà Nội. Nhà hàng toạ lạc tại số 14 phố Ngô Văn Sở, phường Cửa Nam, quận Hoàn Kiếm. Toà nhà 3 tầng được cải tạo tỉ mỉ với phong cách thiết kế nghệ thuật riêng biệt cho mỗi tầng, mỗi phòng mang một bảng màu và chủ đề riêng. Thực đơn kết hợp ẩm thực Việt và Âu đương đại với nguyên liệu cao cấp, thay đổi theo mùa, các món signature như cá hồi vân, vịt quay lu Trung Hoa, bò Wagyu, các món tráng miệng Pháp. Mở cửa 10:00–14:00 và 17:00–22:00 hằng ngày, hotline 0946 398 558. Giá tham khảo 1.500.000–4.000.000 VND/người. Đây là địa chỉ fine dining cao cấp kết hợp giữa kiến trúc Pháp cổ và nghệ thuật ẩm thực hiện đại, là lựa chọn cho các dịp đặc biệt và tiệc doanh nghiệp.',
      keywords: 'hà thành mansion, 14 ngô văn sở, cửa nam, hoàn kiếm, michelin 1 sao 2025 mới, biệt thự pháp 100 tuổi, hà thành mansion fine dining, ha thanh mansion hanoi, michelin star 2025 hanoi',
      sources:
        'https://guide.michelin.com/en/ha-noi/ha-noi_2974158/restaurant/ha-thanh-mansion,https://vietnamtourism.gov.vn/post/63234,https://voz.vn/t/193-nha-hang-quan-an-duoc-michelin-guide-vinh-danh-nam-2026.1247601/'
    },
    en: {
      topic: 'Hà Thành Mansion 14 Ngô Văn Sở Hoàn Kiếm',
      question: 'Tell me about Hà Thành Mansion at 14 Ngô Văn Sở Street, Cửa Nam Ward, Hoàn Kiếm District: One MICHELIN Star 2025 NEW, 100-year-old French mansion, three artfully designed floors, daily 10:00–14:00 and 17:00–22:00.',
      answer:
        'Hà Thành Mansion is a fine-dining restaurant set inside a 100-year-old French colonial villa and honoured with One MICHELIN Star 2025 (new) — one of nine one-star restaurants in Hà Nội. The restaurant sits at 14 Ngô Văn Sở Street, Cửa Nam Ward, Hoàn Kiếm District. The three-storey building has been thoughtfully restored with each floor designed as its own art piece — distinct colour palettes, distinct themes, distinct atmospheres. The menu fuses Vietnamese and contemporary European technique with premium ingredients, changing seasonally; signature dishes include salmon, Chinese-style roast duck, Wagyu beef and refined French-influenced desserts. Open daily 10:00–14:00 and 17:00–22:00, hotline 0946 398 558. Reference price 1,500,000–4,000,000 VND per person. It is a high-end fine-dining address that combines French colonial architecture with contemporary culinary artistry, suited to special occasions and corporate entertaining.',
      keywords: 'ha thanh mansion, 14 ngo van so, cua nam, hoan kiem, michelin 1 star 2025 new, french mansion 100 years, hà thành mansion fine dining, hanoi one michelin star 2025, michelin star hanoi 2025',
      sources:
        'https://guide.michelin.com/en/ha-noi/ha-noi_2974158/restaurant/ha-thanh-mansion,https://vietnamtourism.gov.vn/post/63234,https://voz.vn/t/193-nha-hang-quan-an-duoc-michelin-guide-vinh-danh-nam-2026.1247601/'
    }
  },
  {
    vi: {
      topic: 'Luk Lak 4A Lê Thánh Tông Hoàn Kiếm',
      question: 'Kể về Luk Lak ở 4A Lê Thánh Tông, phường Phan Chu Trinh, Hoàn Kiếm: nhà hàng Campuchia-Việt Michelin Bib Gourmand 2025, không gian Đông Dương, mở 07:30-22:00, phục vụ amok và các môn Khmer.',
      answer:
        'Luk Lak là nhà hàng chuyên ẩm thực Campuchia–Việt được vinh danh trong danh sách Bib Gourmand Michelin 2025 tại Hà Nội, toạ lạc tại số 4A phố Lê Thánh Tông, phường Phan Chu Trinh, quận Hoàn Kiếm — con phố yên tĩnh gần Nhà hát Lớn và khu phố Pháp cổ. Không gian nhà hàng trang trí theo phong cách Đông Dương với mặt tiền cổ kính, sàn gạch hoa, tường vàng, gợi nhớ biệt thự Pháp cổ. Thực đơn đa dạng với các món Campuchia đặc trưng: amok (cá nướng chuối với nước cốt dừa, nghệ, lá chuối), lok lak (thịt bò xào với sốt tiêu đen Khmer), bún kho柬, bánh hẹ Khmer, cơm rang hải sản Khmer. Ngoài ra còn có các món Việt quen thuộc như phở, bún chả, cơm tấm. Giá tham khảo 100.000–250.000 VND/người. Mở cửa 07:30–22:00 hằng ngày, hotline 0943 143 686. Đây là điểm đến phổ biến cho thực khách muốn khám phá ẩm thực Đông Nam Á ngay giữa Hà Nội.',
      keywords: 'luk lak, 4A lê thánh tông, phan chu trinh, hoàn kiếm, michelin bib gourmand 2025, nhà hàng campuchia việt, amok lok lak, luk lak hanoi, cambodian restaurant hanoi',
      sources:
        'https://guide.michelin.com/ph/en/ha-noi/ha-noi_2974158/restaurant/luk-lak,https://tripi.vn/blog/vi/xep-hang/13-dia-diem-ly-tuong-to-chuc-tiec-30-4-1-5-dang-trai-nghiem-tai-ha-noi-tripi,https://emdoi.vn/quan-an-ngon-pho-co/'
    },
    en: {
      topic: 'Luk Lak 4A Lê Thánh Tông Hoàn Kiếm',
      question: 'Tell me about Luk Lak at 4A Lê Thánh Tông Street, Phan Chu Trinh Ward, Hoàn Kiếm District: Cambodian-Vietnamese Michelin Bib Gourmand 2025, Indochinese interior, daily 07:30–22:00, amok and Khmer classics.',
      answer:
        'Luk Lak is a Cambodian–Vietnamese restaurant recognised in the Michelin Bib Gourmand 2025 list for Hà Nội, located at 4A Lê Thánh Tông Street, Phan Chu Trinh Ward, Hoàn Kiếm District — a quiet street near the Hanoi Opera House and the old French Quarter. The interior channels Indochinese elegance with a heritage façade, tiled floors and warm ochre walls reminiscent of French colonial villas. The menu spans Cambodian classics — amok (fish curry steamed in banana leaf with coconut milk and turmeric), lok lak (stir-fried beef with Khmer black-pepper sauce), Khmer noodle soups, Khmer chive cakes and Khmer seafood fried rice — alongside familiar Vietnamese dishes like phở, bún chả and broken rice. Reference price 100,000–250,000 VND per person. Open daily 07:30–22:00, hotline 0943 143 686. It is a popular pick for diners keen to explore South-East Asian cuisine without leaving Hà Nội.',
      keywords: 'luk lak, 4A le thanh tong, phan chu trinh, hoan kiem, michelin bib gourmand 2025, cambodian vietnamese restaurant, amok lok lak, cambodian restaurant hanoi, luk lak hanoi',
      sources:
        'https://guide.michelin.com/ph/en/ha-noi/ha-noi_2974158/restaurant/luk-lak,https://tripi.vn/blog/vi/xep-hang/13-dia-diem-ly-tuong-to-chuc-tiec-30-4-1-5-dang-trai-nghiem-tai-ha-noi-tripi,https://emdoi.vn/quan-an-ngon-pho-co/'
    }
  },
  {
    vi: {
      topic: 'Mr Bảy Miền Tây 79 Hàng Dầu Hoàn Kiếm',
      question: 'Kể về Mr Bảy Miền Tây ở 79 Hàng Dầu, phường Hàng Bông, Hoàn Kiếm: nhà hàng Nam Bộ Michelin Bib Gourmand 2025, món lẩu mắm và cá khoá tộc, mở 11:00-23:00, hotline 110.000 VND.',
      answer:
        'Mr Bảy Miền Tây là nhà hàng ẩm thực Nam Bộ được vinh danh trong danh sách Bib Gourmand Michelin 2025 tại Hà Nội, toạ lạc tại số 79 phố Hàng Dầu, phường Hàng Bông, quận Hoàn Kiếm — gần Hồ Gươm và Nhà hát Lớn. Nhà hàng do đầu bếp Mr Bảy điều hành, phục vụ các món đặc sản miền Tây Nam Bộ chuẩn vị: lẩu mắm (lẩu nước mắm cá linh, bông điên điển), cá kho tộ (cá lóc kho nước dừa trong tộ đất), bún mắm (bún nước mắm Cần Thơ), lẩu cá kèo, ốc bươu nướng chấm muối ớt xanh, chuột đồng nướng, lươn um chuối xanh. Không gian quán mang đậm chất miền Tây với mây tre đan, bộ đồ nhôm, bếp củi. Giá tham khảo 100.000–250.000 VND/người. Mở cửa thứ 2–6: 11:00–23:00; thứ 7–CN: 11:30–23:00. Đây là lựa chọn lý tưởng cho thực khách muốn thưởng thức ẩm thực miền Tây chính gốc giữa lòng Hà Nội.',
      keywords: 'mr bảy miền tây, 79 hàng dầu, hàng bông, hoàn kiếm, michelin bib gourmand 2025, nhà hàng nam bộ hà nội, lẩu mắm cá kho tộ, mr bay mien tay, southern vietnamese hanoi',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/mr-bay-mien-tay,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Mr Bảy Miền Tây 79 Hàng Dầu Hoàn Kiếm',
      question: 'Tell me about Mr Bảy Miền Tây at 79 Hàng Dầu Street, Hàng Bông Ward, Hoàn Kiếm District: Southern Vietnamese Michelin Bib Gourmand 2025, lẩu mắm and cá kho tộ, daily 11:00–23:00.',
      answer:
        'Mr Bảy Miền Tây is a Southern Vietnamese restaurant recognised in the Michelin Bib Gourmand 2025 list for Hà Nội, located at 79 Hàng Dầu Street, Hàng Bông Ward, Hoàn Kiếm District — near Hoàn Kiếm Lake and the Opera House. The restaurant is run by chef Mr Bảy and serves authentic Mekong Delta specialities: lẩu mắm (fish-sauce hotpot with cá linh river fish and điên điển water lilies), cá kho tộ (caramelised catfish braised in coconut water in a clay pot), bún mắm (Cần Thơ fermented-fish noodle soup), lẩu cá kèo (goby hotpot), ốc bươu grilled with salt-and-chili, chuột đồng (field rat) grilled and lươn um chuối xanh (eel braised with green banana). The dining room is decorated with a Mekong Delta touch — bamboo, woven baskets, aluminium cookware, a wood-fired stove. Reference price 100,000–250,000 VND per person. Open Mon–Fri 11:00–23:00, Sat–Sun 11:30–23:00. It is the address of choice for diners wanting authentic Southern Việt Nam food in central Hà Nội.',
      keywords: 'mr bay mien tay, 79 hang dieu, hang bong, hoan kiem, michelin bib gourmand 2025, southern vietnamese restaurant hanoi, lau mam ca kho to, southern vietnamese hanoi, mr bảy miền tây',
      sources:
        'https://guide.michelin.com/us/en/ha-noi/ha-noi_2974158/restaurant/mr-bay-mien-tay,https://vietnamtourism.gov.vn/post/63234'
    }
  },
  {
    vi: {
      topic: 'Habakuk Alley 4 Phan Huy Chú Hoàn Kiếm',
      question: 'Kể về Habakuk ở Alley 4, Phan Huy Chú, phường Hoàn Kiếm: nhà hàng European Contemporary Michelin Bib Gourmand, không gian boutique nhỏ, mở 08:00-22:30, hotline 0389 682 892.',
      answer:
        'Habakuk là nhà hàng European Contemporary được vinh danh trong danh sách Bib Gourmand Michelin 2025 tại Hà Nội, toạ lạc tại Alley 4 (ngõ 4), phố Phan Huy Chú, phường Hoàn Kiếm — con phố nhỏ nằm giữa khu phố Pháp cổ, cách Nhà hát Lớn và Hồ Hoàn Kiếm chỉ vài phút đi bộ. Không gian nhà hàng boutique nhỏ, thiết kế hiện đại kiểu Bắc Âu với đồ gỗ sáng màu, ánh sáng tự nhiên, tường gạch trần và cây xanh trang trí, sức chứa khoảng 30 khách. Thực đơn là sự kết hợp giữa ẩm thực châu Âu đương đại và sáng tạo Việt Nam: các món như bò Wagyu áp chảo với sốt tiêu đen, cá hồi áp chảo với risotto nấm truffle, gan ngỗng với sốt cam, và các phiên bản sáng tạo của phở, gỏi cuốn, bánh xèo. Giá tham khảo 250.000–500.000 VND/người. Mở cửa 08:00–22:30 hằng ngày, hotline 0389 682 892. Đây là địa chỉ lý tưởng cho bữa trưa/brunch hoặc bữa tối lãng mạn giữa lòng phố cổ Hà Nội.',
      keywords: 'habakuk, alley 4 phan huy chú, hoàn kiếm, michelin bib gourmand 2025, european contemporary hanoi, habakuk restaurant hanoi, modern european hanoi, michelin selected european',
      sources:
        'https://guide.michelin.com/ca/en/ha-noi/ha-noi_2974158/restaurant/habakuk,https://vietnamtourism.gov.vn/post/63234'
    },
    en: {
      topic: 'Habakuk Alley 4 Phan Huy Chú Hoàn Kiếm',
      question: 'Tell me about Habakuk at Alley 4, Phan Huy Chú Street, Hoàn Kiếm Ward: European Contemporary Michelin Bib Gourmand 2025, boutique interior, daily 08:00–22:30, hotline +84 389 682 892.',
      answer:
        'Habakuk is a European Contemporary restaurant recognised in the Michelin Bib Gourmand 2025 list for Hà Nội, located at Alley 4 Phan Huy Chú Street, Hoàn Kiếm Ward — a small street in the old French Quarter, a short walk from the Opera House and Hoàn Kiếm Lake. The boutique dining room seats around thirty and is designed in modern Nordic style: pale wood, natural light, exposed brick and greenery. The menu fuses contemporary European technique with Vietnamese creative flair: Wagyu beef with black-pepper sauce, pan-seared salmon with mushroom-truffle risotto, foie gras with orange sauce, and creative reinterpretations of phở, gỏi cuốn and bánh xèo. Reference price 250,000–500,000 VND per person. Open daily 08:00–22:30, hotline +84 389 682 892. It is a natural pick for brunch or a romantic dinner in the heart of the Old Quarter.',
      keywords: 'habakuk, alley 4 phan huy chu, hoan kiem, michelin bib gourmand 2025, european contemporary hanoi, habakuk restaurant hanoi, modern european hanoi, boutique restaurant hanoi, habakuk michelin',
      sources:
        'https://guide.michelin.com/ca/en/ha-noi/ha-noi_2974158/restaurant/habakuk,https://vietnamtourism.gov.vn/post/63234'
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
-- V-32.26 -- KB food Michelin deferred round 1 (1-star + Bib Gourmand)
-- =============================================================
-- V-32.26 = 6 venues deferred from V-32.25 (Michelin deferred list):
--
-- 6 venues × vi+en = 12 rows:
--  1. Hibana by Koki       (11 Lê Phụng Hiểu, Hoàn Kiếm)   1 Michelin Star, teppanyaki
--  2. T.U.N.G Dining       (2C Quang Trung, Hoàn Kiếm)      Michelin Selected European Contemporary
--  3. Hà Thành Mansion     (14 Ngô Văn Sở, Hoàn Kiếm)       1 Michelin Star 2025 NEW
--  4. Luk Lak              (4A Lê Thánh Tông, Hoàn Kiếm)    Bib Gourmand 2025, Cambodian
--  5. Mr Bảy Miền Tây      (79 Hàng Dầu, Hoàn Kiếm)         Bib Gourmand 2025, Southern VN
--  6. Habakuk              (Alley 4 Phan Huy Chú, Hoàn Kiếm) Bib Gourmand 2025, European
--
-- Sources tier 1: guide.michelin.com (official), vietnamtourism.gov.vn
-- Sources tier 2: tripi.vn, emdoi.vn, livingnomads.com
--
-- Run:
--   docker exec -i vitale_db psql -U postgres -d vitale_db \\
--     -v ON_ERROR_STOP=1 -f /tmp/insert_kb_v026.sql

BEGIN;

DELETE FROM hanoi_knowledge
WHERE category = 'food'
  AND topic IN (
    'Hibana by Koki 11 Lê Phụng Hiểu Hoàn Kiếm',
    'T.U.N.G Dining 2C Quang Trung Hoàn Kiếm',
    'Hà Thành Mansion 14 Ngô Văn Sở Hoàn Kiếm',
    'Luk Lak 4A Lê Thánh Tông Hoàn Kiếm',
    'Mr Bảy Miền Tây 79 Hàng Dầu Hoàn Kiếm',
    'Habakuk Alley 4 Phan Huy Chú Hoàn Kiếm'
  );

`;

const sql = header + rows.join('\n\n') + '\n\nCOMMIT;\n';

const outPath = path.join(__dirname, 'insert_kb_v026.sql');
fs.writeFileSync(outPath, sql, { encoding: 'utf8' });
console.log(`Wrote ${outPath} (${sql.length} chars, ${rows.length} INSERTs)`);