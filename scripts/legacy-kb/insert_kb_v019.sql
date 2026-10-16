-- =============================================================
-- V-32.19 — KB food Phố Cổ (Old Quarter, Hoàn Kiếm)
-- =============================================================
-- User request 01:44 (chat 12:14): "research tất cả các quán được recommend
-- or nổi tiếng or nhiều sao ở khu vực đó chứ không chỉ riêng 1 món hay quán
-- nào cả". V-32.19 = Phố Cổ (Old Quarter) comprehensive pass.
--
-- 6 venues × vi+en = 12 rows:
--  1. Phở Bát Đàn          (49 Bát Đàn)         Michelin Bib Gourmand 2023-2026
--  2. Bún Thang Hàng Hòm   (11 Hàng Hòm)        6h30-21h30, 20-33k VND
--  3. Bánh Cuốn Thanh Vân  (12 Hàng Gà)         Michelin Bib Gourmand 2025
--  4. Xôi Yến              (35B Nguyễn Hữu Huân) since 1997
--  5. Ô mai Hàng Đường     (7 Hàng Đường)       72 năm Quế Hương
--  6. Bia hơi phố cổ       (Tạ Hiện / Lương Ngọc Quyến corner) cultural topic
--
-- Skip (already V-32.18): Chả Cá Lã Vọng, Cà phê Giảng, Bún chả Hương Liên.
--
-- Source hierarchy:
--   Tier 2 (no Wikipedia for individual venues, but Vietnamnet + Vietnam.tourism):
--     - vietnammm.com, mia.vn, vietnamairlines, vietnamtourism, hanoionline.vn,
--       haron.com.vn, vinpearl.com, bazantravel.com, tripi.vn, mytour.vn
--   Tier 1 (Wikipedia for the cultural topic bia hơi):
--     - vi.wikipedia.org/wiki/Bia_hơi
--
-- Run:
--   docker exec -i vitale_db psql -U postgres -d vitale_db \
--     -v ON_ERROR_STOP=1 -f /tmp/insert_kb_v019.sql

BEGIN;

DELETE FROM hanoi_knowledge
WHERE category = 'food'
  AND topic IN (
    'Phở Bát Đàn 49 Bát Đàn Hoàn Kiếm',
    'Bún Thang Hàng Hòm 11 Hàng Hòm Hoàn Kiếm',
    'Bánh Cuốn Thanh Vân 12 Hàng Gà Hoàn Kiếm',
    'Xôi Yến 35B Nguyễn Hữu Huân Hoàn Kiếm',
    'Ô mai Hàng Đường 7 Hàng Đường Hoàn Kiếm',
    'Bia hơi phố cổ Tạ Hiện Lương Ngọc Quyến Hoàn Kiếm'
  );

-- VI: Phở Bát Đàn
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Phở Bát Đàn 49 Bát Đàn Hoàn Kiếm',
    'Kể về Phở Bát Đàn ở 49 Bát Đàn phố cổ Hoàn Kiếm: hơn 70 năm tuổi, nước dùng ninh xương không mì chính, văn hóa xếp hàng tự bưng, và danh hiệu Michelin Bib Gourmand.',
    'Phở Bát Đàn là quán phở bò gia truyền lâu đời bậc nhất Hà Nội, tọa lạc tại số 49 phố Bát Đàn, phường Cửa Đông, quận Hoàn Kiếm, cách Hồ Gươm khoảng 800m về hướng tây-bắc trong lòng phố cổ. Quán mở từ hơn 70 năm trước, bàn ghế từ nửa thế kỷ nay gần như giữ nguyên, vẫn nấu theo lối cũ: ninh nước dùng bằng xương ống, nêm nước mắm và gần như không dùng mì chính, tạo vị ngọt thanh đặc trưng. Menu cực gọn chỉ ba loại: phở tái, phở chín, phở tái nạm, ăn kèm quẩy nóng, giá 50.000-60.000 VND/bát. Quán bán hai khung giờ: sáng 6:00-10:00 và tối 18:00-20:30, thường hết hàng sớm nên đến trước 9:00 sáng. Văn hóa đặc trưng: khách xếp hàng ngoài cửa, trả tiền trước rồi tự tay bê bát phở nóng về chỗ ngồi. Từ 2023, Phở Bát Đàn được Michelin Guide đưa vào hạng mục Bib Gourmand (tên trong danh sách: Phở Gia Truyền, 49 Bát Đàn) và duy trì danh hiệu này trong danh sách 2026. Phố Bát Đàn vốn là phố nghề gốm (đồ đàn) thời Lê, nay nổi tiếng với phở và nhiều cửa hàng thủ công truyền thống.',
    'vi',
    'pho bat dan, pho bo, 49 bat dan, pho co, hoan kiem, michelin bib gourmand, pho gia truyen, xep hang tu bong, nuoc dung xuong, pho ha noi',
    'https://vietnammm.com/pho-bat-dan/,https://vtc2.vn/pho-bat-dan-385.html',
    true,
    NOW()
);

-- EN: Phở Bát Đàn
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Phở Bát Đàn 49 Bát Đàn Hoàn Kiếm',
    'Tell me about Phở Bát Đàn at 49 Bát Đàn Street in Hanoi Old Quarter: 70+ year history, traditional bone-simmered broth without MSG, self-serve culture, and Michelin Bib Gourmand recognition.',
    'Phở Bát Đàn is one of Hà Nội most storied beef phở shops, located at 49 Bát Đàn Street in Cửa Đông Ward, Hoàn Kiếm District, about 800m northwest of Hoàn Kiếm Lake in the heart of the Old Quarter. The shop has been operating for over 70 years with the same worn wooden furniture, simmering broth the old way: beef bones only, fish sauce for seasoning, virtually no MSG, yielding the clear, naturally sweet broth that phở connoisseurs praise. The menu is remarkably tight: just phở tái (rare beef), phở chín (well-done brisket), and phở tái nạm (rare beef with flank), served with crispy quẩy (fried dough sticks) for 50,000-60,000 VND per bowl. Service is split: 6:00-10:00 in the morning and 18:00-20:30 in the evening, with the morning batch often sold out by 9:00. The defining ritual: customers queue on the sidewalk, pay upfront, and carry their own steaming bowl to a plastic stool. Since 2023, Phở Bát Đàn has held a Michelin Bib Gourmand (listed under the family name Phở Gia Truyền, 49 Bát Đàn) and retained it in the 2026 guide. Bát Đàn Street was historically a ceramic-ware (đồ đàn) quarter under the Lê Dynasty; today the phở shop stands alongside preserved traditional craft stores.',
    'en',
    'pho bat dan, beef pho, 49 bat dan, old quarter, hoan kiem, michelin bib gourmand, pho gia truyen, self serve, bone broth, hanoi pho',
    'https://vietnammm.com/pho-bat-dan/,https://vtc2.vn/pho-bat-dan-385.html',
    true,
    NOW()
);

-- VI: Bún Thang Hàng Hòm
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Bún Thang Hàng Hòm 11 Hàng Hòm Hoàn Kiếm',
    'Kể về Bún Thang Hàng Hòm ở phố cổ: món Thăng Long đệ nhất bún với 20 nguyên liệu, trứng gà rán mỏng, lườn gà xé, giò lụa, ruốc tôm, nước dùng gà-mực và tinh dầu cà cuống.',
    'Bún Thang Hàng Hòm là quán bún thang nổi tiếng giữa lòng phố cổ, địa chỉ 11 Hàng Hòm, phường Hàng Bồ, quận Hoàn Kiếm, mở cửa 6:30-21:30 hằng ngày với giá 20.000-33.000 VND/bát. Bún thang được mệnh danh là Thăng Long đệ nhất bún, cần tới gần 20 nguyên liệu mới hoàn chỉnh một tô: sợi bún trắng nhỏ làm nền, bên trên là trứng gà rán mỏng thái chỉ, lườn gà xé phay, giò lụa thái sợi, ruốc tôm rắc đều, củ cải ngâm (ca-la-thầu) giòn tan. Nước dùng phải trong, ngọt thanh, tổng hợp từ xương gà và mực khô, chan vừa đủ ngập bún. Đặc biệt, người Hà Nội xưa thường chấm thêm tinh dầu cà cuống (một giọt đầu tăm) để tạo hương thơm đặc trưng không lẫn vào đâu được. Quán có cả phiên bản bún thang khô (nước dùng tráng qua bún cho nóng thay vì chan ngập). Quán nằm ngay khu phố nghề cổ gần chợ Hàng Da, phù hợp dừng chân sau khi đi bộ tham quan 36 phố phường.',
    'vi',
    'bun thang, hang hom, pho co, hoan kiem, thang long de nhat bun, 20 nguyen lieu, trung ga ran, luon ga xe, gio lua, ruoc tom, nuoc dung ga muc, tinh dau ca cuong',
    'https://tripi.vn/blog/vi/am-thuc/hanh-trinh-thuong-thuc-bun-thang-ha-noi-dac-san-tru-danh-dat-thang-long-tripi,https://bazantravel.com/top-5-nhung-mon-an-ngon-phai-thu-khi-toi-ha-noi/',
    true,
    NOW()
);

-- EN: Bún Thang Hàng Hòm
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Bún Thang Hàng Hòm 11 Hàng Hòm Hoàn Kiếm',
    'Tell me about Bún Thang Hàng Hòm at 11 Hàng Hòm Street in the Old Quarter: Thăng Long signature noodle with 20 ingredients, chicken-egg ribbons, shredded chicken, Vietnamese ham, dried shrimp, and cà cuống essence.',
    'Bún Thang Hàng Hòm is the most iconic bún thang shop in central Hà Nội, located at 11 Hàng Hòm Street in Hàng Bồ Ward, Hoàn Kiếm District, open 6:30-21:30 daily at 20,000-33,000 VND per bowl. The dish is called Thăng Long đệ nhất bún (Thăng Long first noodle) and is famously assembled from nearly 20 ingredients: thin white rice vermicelli forms the base, topped with paper-thin fried egg ribbons, shredded poached chicken breast, julienned Vietnamese giò lụa ham, dried shrimp floss (ruốc tôm), and pickled daikon (củ cải ca-la-thầu). The broth must be crystal-clear, gently sweet, built from chicken bones and dried squid, and poured just enough to veil the noodles. Authentic Hà Nội style adds a tiny drop of cà cuống essence (giant water bug) for an unmistakable floral aroma. A dry variant (bún thang khô) is also served, with broth ladled over the noodles rather than pooled. The shop sits in the historic 36-street craft quarter near Hàng Da Market, ideal for a meal between Old Quarter sightseeing stops.',
    'en',
    'bun thang, hang hom, old quarter, hoan kiem, thang long signature, 20 ingredients, egg ribbons, shredded chicken, gio lua, dried shrimp, chicken squid broth, ca cuong essence',
    'https://tripi.vn/blog/vi/am-thuc/hanh-trinh-thuong-thuc-bun-thang-ha-noi-dac-san-tru-danh-dat-thang-long-tripi,https://bazantravel.com/top-5-nhung-mon-an-ngon-phai-thu-khi-toi-ha-noi/',
    true,
    NOW()
);

-- VI: Bánh Cuốn Thanh Vân
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Bánh Cuốn Thanh Vân 12 Hàng Gà Hoàn Kiếm',
    'Kể về Bánh Cuốn Thanh Vân ở phố Hàng Gà phố cổ: 4 đời gia truyền từ 1973, bánh tráng mỏng cuốn nhân thịt nạc-mộc nhĩ, chả quế, nước mắm cà cuống đặc trưng Hà Nội, danh hiệu Michelin Bib Gourmand 2025.',
    'Bánh Cuốn Thanh Vân là thương hiệu bánh cuốn gia truyền nổi tiếng bậc nhất Hà Nội với 4 đời làm nghề, tọa lạc tại cơ sở chính số 12 (nhiều nguồn ghi 81-87) phố Hàng Gà, phường Hoàn Kiếm, quận Hoàn Kiếm, mở cửa 6:30-14:00 và 17:00-22:00, giá 25.000-35.000 VND/phần. Bánh cuốn ở đây tráng mỏng tang bằng bột gạo trắng ngần, nhân thịt nạc heo xay trộn mộc nhĩ đen thái nhỏ, khi ăn cuốn cùng chả quế (giò lụa gia vị quế) thái lát và đậu rán giòn. Nước chấm là nước mắm pha chế riêng theo công thức Hà Nội cổ, thêm tinh dầu cà cuống cho hương thơm đặc trưng. Quán bắt đầu từ năm 1973 và đã nhận danh hiệu Michelin Bib Gourmand 2025. Phố Hàng Gà vốn là phố nghề buôn bán gia cầm (gà, vịt, ngan, ngỗng) thời Lê, nay vẫn còn nhiều cửa hàng ẩm thực truyền thống và gần các điểm tham quan như đền Bạch Mã và Hồ Gươm.',
    'vi',
    'banh cuon, thanh van, hang ga, pho co, hoan kiem, 4 doi gia truyen, 1973, thit nac moc nhi, cha que, nuoc mam ca cuong, michelin bib gourmand 2025, banh cuon ha noi',
    'https://mytour.vn/vi/blog/bai-viet/banh-cuon-ha-noi-13-dia-diem-hap-dan-huong-vi-tuyet-voi.html,https://mia.vn/cam-nang-du-lich/banh-cuon-gia-truyen-thanh-van-21523',
    true,
    NOW()
);

-- EN: Bánh Cuốn Thanh Vân
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Bánh Cuốn Thanh Vân 12 Hàng Gà Hoàn Kiếm',
    'Tell me about Bánh Cuốn Thanh Vân at 12 Hàng Gà Street in the Old Quarter: 4-generation family recipe since 1973, paper-thin steamed rice rolls with minced pork and wood-ear mushroom, served with chả quế and cà cuống-infused nước chấm, Michelin Bib Gourmand 2025.',
    'Bánh Cuốn Thanh Vân is Hà Nội most celebrated steamed rice roll shop, a four-generation family business founded in 1973, headquartered at 12 (some sources cite 81-87) Hàng Gà Street, Hoàn Kiếm Ward, Hoàn Kiếm District, open 6:30-14:00 and 17:00-22:00 at 25,000-35,000 VND per portion. The rolls are paper-thin sheets of steamed rice flour wrapped around a filling of minced pork and finely chopped black wood-ear mushroom, served with sliced chả quế (pork sausage seasoned with cinnamon and annatto) and golden fried tofu. The signature nước chấm is a fish-sauce dip blended in the traditional Hà Nội style, with a few drops of cà cuống (giant water bug) essence that gives the dish its unmistakable floral aroma. The shop earned a Michelin Bib Gourmand in 2025, joining the citys elite street-food cohort. Hàng Gà Street was historically the poultry quarter (gà = chicken, vịt = duck, ngan = muscovy duck, ngỗng = goose) under the Lê Dynasty, and remains a corridor of traditional food shops close to landmarks like Bạch Mã Temple and Hoàn Kiếm Lake.',
    'en',
    'banh cuon, thanh van, hang ga, old quarter, hoan kiem, 4 generation, 1973, pork wood ear mushroom, cha que, fish sauce ca cuong, michelin bib gourmand 2025, hanoi steamed rolls',
    'https://mytour.vn/vi/blog/bai-viet/banh-cuon-ha-noi-13-dia-diem-hap-dan-huong-vi-tuyet-voi.html,https://mia.vn/cam-nang-du-lich/banh-cuon-gia-truyen-thanh-van-21523',
    true,
    NOW()
);

-- VI: Xôi Yến
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Xôi Yến 35B Nguyễn Hữu Huân Hoàn Kiếm',
    'Kể về Xôi Yến ở Nguyễn Hữu Huân gần Hồ Gươm: quán xôi Hà Nội từ 1997, đủ 10-12 loại xôi (xôi xéo, xôi gà, xôi lạc, xôi ngô) với topping đa dạng và giờ mở cửa thuận tiện từ sáng đến tối.',
    'Xôi Yến là quán xôi nổi tiếng tại 35B Nguyễn Hữu Huân, phường Hoàn Kiếm, quận Hoàn Kiếm, cơ sở chính ngay sát Hồ Gươm, mở cửa 6:30-22:00 mỗi ngày với giá 30.000-50.000 VND/người. Quán ra đời từ năm 1997 và là điểm ăn sáng quen thuộc của dân văn phòng, học sinh-sinh viên và khách du lịch quanh khu phố cổ. Thực đơn có tới 10-12 loại xôi, từ xôi xéo (xôi đỗ xanh trộn mỡ hành đặc trưng Hà Nội), xôi lạc, xôi ngô, xôi gà, xôi thập cẩm, đến các phiên bản hiện đại hơn như xôi bát cúng. Mỗi phần xôi đi kèm topping đa dạng: trứng kho, chả lụa, lạp xưởng, gà xào nấm, ruốc, hành phi. Đặc biệt xôi xéo ở đây nấu từ nếp dẻo thơm trộn đỗ xanh tán nhuyễn với mỡ hành béo ngậy, tạo sắc vàng óng đặc trưng. Cơ sở thứ hai tại 29A Trần Hưng Đạo, phường Cửa Nam, thuận tiện cho khu vực phía tây Hồ Gươm.',
    'vi',
    'xoi yen, xoi, nguyen huu huan, ho guom, hoan kiem, xoi xeo, xoi ga, xoi lac, xoi ngo, do xanh mo hanh, 1997, pho co, an sang ha noi',
    'https://www.vietnamairlines.com/kh/vi/plan-book/travel/travel-guide/an-sang-ha-noi,https://vinpearl.com/vi/25-mon-ngon-pho-co-ha-noi-noi-tieng',
    true,
    NOW()
);

-- EN: Xôi Yến
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Xôi Yến 35B Nguyễn Hữu Huân Hoàn Kiếm',
    'Tell me about Xôi Yến at 35B Nguyễn Hữu Huân near Hoàn Kiếm Lake: a 1997 sticky-rice specialist with 10+ varieties (xôi xéo, chicken, peanut, corn) and varied toppings, open early morning until late evening.',
    'Xôi Yến is a popular sticky-rice (xôi) eatery at 35B Nguyễn Hữu Huân Street, Hoàn Kiếm Ward, just steps from Hoàn Kiếm Lake in the Old Quarter, open 6:30-22:00 daily at 30,000-50,000 VND per portion. Founded in 1997, it is a go-to breakfast spot for office workers, students, and visitors exploring the Old Quarter. The menu spans 10-12 varieties: xôi xéo (the Hà Nội classic of glutinous rice mixed with mung bean and fragrant scallion fat, bright yellow), xôi lạc (peanut), xôi ngô (corn), xôi gà (chicken), and assorted mixed plates, with optional toppings including braised egg, chả lụa, lạp xưởng (sausage), chicken-and-mushroom stir-fry, shredded pork floss, and crispy shallots. The signature xôi xéo uses sticky rice steamed until tender then folded with crushed mung bean and sizzling scallion fat, yielding the iconic deep yellow sheen. A second branch at 29A Trần Hưng Đạo in Cửa Nam Ward serves the western side of Hoàn Kiếm Lake.',
    'en',
    'xoi yen, sticky rice, nguyen huu huan, hoan kiem lake, xoi xeo, mung bean, scallion fat, 1997, old quarter, hanoi breakfast',
    'https://www.vietnamairlines.com/kh/vi/plan-book/travel/travel-guide/an-sang-ha-noi,https://vinpearl.com/vi/25-mon-ngon-pho-co-ha-noi-noi-tieng',
    true,
    NOW()
);

-- VI: Ô mai Hàng Đường
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Ô mai Hàng Đường 7 Hàng Đường Hoàn Kiếm',
    'Kể về Ô mai Hàng Đường - phố ô mai Tết truyền thống của Hà Nội: các hộ gia đình 72 năm tuổi như Quế Hương số 7, các loại ô mai mơ mận chanh muối, mứt gừng, mứt sen và văn hóa mứt Tết Hà Nội.',
    'Phố Hàng Đường trong khu phố cổ Hoàn Kiếm từ lâu được mệnh danh là phố ô mai của Hà Nội, nơi các hộ gia đình có truyền thống làm mứt, ô mai từ thời Pháp thuộc. Tiêu biểu là cửa hàng Quế Hương tại số 7 Hàng Đường với 72 năm liên tục, gìn giữ công thức ô mai muối (mơ, mận, chanh, sấu, quất, cóc, đào) và mứt truyền thống (gừng, dừa, sen, bí, quất). Nguyên liệu chính là trái cây vùng núi phía Bắc: mơ Sơn La, mận Bắc Hà, gừng Cao Bằng, sấu Tuyên Quang. Những ngày cận Tết Nguyên Đán, cả phố thơm mùi mứt sên đường, trở thành điểm đến mua quà Tết truyền thống cho người Hà Nội và du khách. Ô mai Hàng Đường không phải món ăn hằng ngày mà là thức quà, kỷ vật văn hóa gắn liền với ký ức nhiều thế hệ về mùa Tết cổ truyền: vị chua ngọt, cay ấm, mùi thảo mộc. Phố Hàng Đường nằm trong 36 phố phường truyền thống, gần chợ Đồng Xuân và cửa ô Quan Chương Dương.',
    'vi',
    'o mai, hang duong, pho co, hoan kiem, que huong, mut tet, mut gung, mut sen, o mai mo, o mai man, 72 nam, pho o mai, tet ha noi',
    'https://vi.wikipedia.org/wiki/H%C3%A0ng_%C4%90%C6%B0%E1%BB%9Dng,https://hanoionline.vn/o-mai-hang-duong-vi-tet-trong-ky-uc-ha-noi-385007.htm',
    true,
    NOW()
);

-- EN: Ô mai Hàng Đường
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Ô mai Hàng Đường 7 Hàng Đường Hoàn Kiếm',
    'Tell me about Ô mai Hàng Đường - the Tết-preserved-fruit street in Hà Nội Old Quarter: 72-year-old family shops like Quế Hương at #7, salted apricot/plum/lime preserves, ginger candy, lotus seed candy, and the cultural role of mứt Tết.',
    'Hàng Đường Street in the Hoàn Kiếm Old Quarter is Hà Nội traditional preserved-fruit street, home to family workshops producing mứt (candied fruit) and ô mai (salted-dried fruit) since the French colonial era. The flagship Quế Hương shop at 7 Hàng Đường has been operating continuously for 72 years, preserving recipes for salted ô mai (apricot, plum, lime, sấu dracontomelon, quất kumquat, green mango, peach) and traditional mứt (ginger, coconut, lotus seed, pumpkin, kumquat). Key ingredients come from northern mountain provinces: apricots from Sơn La, plums from Bắc Hà, ginger from Cao Bằng, sấu from Tuyên Quang. In the weeks before Tết, the entire street fills with the sweet, caramelized fragrance of sugar being cooked down, becoming the go-to destination for traditional Tết gifts. Ô mai Hàng Đường is not an everyday snack but a cultural artifact tied to generations of Hà Nội Tết memories: sweet-sour, spicy-warm, herbal. The street sits within the historic 36-street craft quarter near Đồng Xuân Market and Chương Dương Gate.',
    'en',
    'o mai, hang duong, old quarter, hoan kiem, que huong, mut tet, ginger candy, lotus seed, salted apricot, salted plum, 72 years, preserved fruit street, hanoi tet',
    'https://vi.wikipedia.org/wiki/H%C3%A0ng_%C4%90%C6%B0%E1%BB%9Dng,https://hanoionline.vn/o-mai-hang-duong-vi-tet-trong-ky-uc-ha-noi-385007.htm',
    true,
    NOW()
);

-- VI: Bia hơi phố cổ (cultural)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Bia hơi phố cổ Tạ Hiện Lương Ngọc Quyến Hoàn Kiếm',
    'Kể về văn hóa bia hơi Hà Nội: loại bia tươi 3-4% cồn ủ hằng ngày, giá 5.000-25.000 VND/cốc, uống trên ghế nhựa vỉa hè tại ngã tư Tạ Hiện - Lương Ngọc Quyến, Mã Mây, Bát Đàn trong phố cổ.',
    'Bia hơi là loại bia tươi (fresh draft beer) đặc trưng của Hà Nội, được ủ hằng ngày với công nghệ không tiệt trùng kế thừa từ thời Pháp thuộc, nồng độ cồn nhẹ 3-4%, vị hơi đắng nhẹ, uống mát lạnh trong ngày. Bia được chở bằng thùng thép đến các quán góc phố mỗi sáng, bán với giá 5.000-15.000 VND/cốc ở quán bình dân, lên đến 20.000-25.000 VND tại khu du lịch Tạ Hiện. Nghi thức bia hơi là một phần văn hóa đường phố Hà Nội: ghế nhựa thấp kê vỉa hè, mặt quay ra đường, người phục vụ rót bia từ thùng kim loại, không cần gọi món - mặc định là bia. Khi uống nhóm, người trẻ nhất rót cho người lớn tuổi, cùng nâng cốc và đếm một-hai-ba-yo trước khi uống. Các điểm bia hơi nổi tiếng phố cổ: ngã tư Tạ Hiện - Lương Ngọc Quyến (đông đúc, nhiều khách Tây), phố Mã Mây (dân địa phương, giá 7.000 VND), phố Bát Đàn (rẻ nhất 6.000 VND), phố Hàng Tre (yên tĩnh), 50 Bát Đàn (Bia hơi Hà Nội - góc chuẩn vị xưa).',
    'vi',
    'bia hoi, pho co, ta hien, luong ngoc quyen, ma may, bat dan, hang tre, bia tuoi ha noi, ghe nhua via he, van hoa bia hoi, viet nam bia tuoi, 3-4% con',
    'https://www.vietnamtourism.com/vi/bia-hoi-van-hoa-bia-tuoi-ha-noi-va-nhung-ia-iem-thuong-thuc,https://vietnamkb.com/vi/food/bia-hoi-culture',
    true,
    NOW()
);

-- EN: Bia hơi phố cổ (cultural)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Bia hơi phố cổ Tạ Hiện Lương Ngọc Quyến Hoàn Kiếm',
    'Tell me about bia hơi (fresh draft beer) in Hà Nội Old Quarter: 3-4% ABV unsterilized daily-brewed beer, 5,000-25,000 VND per glass, served on plastic stools at street corners like Tạ Hiện - Lương Ngọc Quyến intersection, Mã Mây, Bát Đàn, Hàng Tre.',
    'Bia hơi (fresh draft beer) is Hà Nội most democratic street-side drink, brewed daily using unsterilized, non-preservative lager techniques inherited from the French colonial era, with light 3-4% ABV and a faintly bitter, refreshing flavor meant to be consumed the same day. The beer is delivered in steel drums to corner shops each morning and poured into small glasses at 5,000-15,000 VND at local joints and up to 20,000-25,000 VND in the tourist-heavy Tạ Hiện corner. The ritual is uniquely Hà Nội: tiny plastic stools on the sidewalk, drinkers facing the street, the server assumes you want bia hơi (no menu needed). When drinking in groups, the youngest person pours for elders; everyone raises glasses and counts một-hai-ba-yo (1-2-3-yo) before drinking. Famous bia hơi corners in the Old Quarter: Tạ Hiện - Lương Ngọc Quyến intersection (loud, mixed crowd), Mã Mây Street (mostly locals, 7,000 VND), Bát Đàn Street (cheapest at 6,000 VND), Hàng Tre (quiet), and 50 Bát Đàn (Bia hơi Hà Nội - the classic authentic corner).',
    'en',
    'bia hoi, fresh draft beer, pho co, ta hien corner, luong ngoc quyen, ma may, bat dan, hang tre, hanoi street beer, plastic stools, daily brew, 3-4% abv',
    'https://www.vietnamtourism.com/vi/bia-hoi-van-hoa-bia-tuoi-ha-noi-va-nhung-ia-iem-thuong-thuc,https://vietnamkb.com/vi/food/bia-hoi-culture',
    true,
    NOW()
);

COMMIT;

SELECT category, language, count(*) AS n
FROM hanoi_knowledge
WHERE category = 'food'
GROUP BY category, language
ORDER BY language;
