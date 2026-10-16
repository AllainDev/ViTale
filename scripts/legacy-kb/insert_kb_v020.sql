-- =============================================================
-- V-32.20 -- KB food Hai Bà Trưng (Bún Chả Obama neighborhood)
-- =============================================================
-- V-32.20 = Hai Bà Trưng district comprehensive pass.
-- Phố Lò Đúc và Mai Hắc Đế là 2 trục ẩm thực chính của quận.
--
-- 6 venues × vi+en = 12 rows:
--  1. Phở Thìn         (13 Lò Đúc)         since 1979, phở bò tái lăn
--  2. Xôi Bự          (61 Lò Đúc)         since ~2005, xôi cá rô đồng
--  3. Chả rươi Hằng Béo (244 Lò Đúc)       mùa rươi tháng 9-3 âm lịch
--  4. Bún Chả 38       (38 Mai Hắc Đế)     quán địa phương lâu năm
--  5. Cơm gà 123       (55 Huế)            cơm gà Hải Nam
--  6. Vua chả cá       (76A Mai Hắc Đế)    chả cá phi-lê cá lăng
--
-- Skip (already V-32.18): Bún chả Hương Liên (24 Lê Văn Hưu).
--
-- Sources (tier 2, no Wikipedia for individual shops):
--   - vietnammm.com, dulichvietnam, greensm.com, propertyplus.vn, bloganchoi
--
-- Run:
--   docker exec -i vitale_db psql -U postgres -d vitale_db \
--     -v ON_ERROR_STOP=1 -f /tmp/insert_kb_v020.sql

BEGIN;

DELETE FROM hanoi_knowledge
WHERE category = 'food'
  AND topic IN (
    'Phở Thìn 13 Lò Đúc Hai Bà Trưng',
    'Xôi Bự 61 Lò Đúc Hai Bà Trưng',
    'Chả rươi Hằng Béo 244 Lò Đúc Hai Bà Trưng',
    'Bún Chả 38 Mai Hắc Đế Hai Bà Trưng',
    'Cơm gà 123 55 Huế Hai Bà Trưng',
    'Vua chả cá 76A Mai Hắc Đế Hai Bà Trưng'
  );

-- VI: Phở Thìn 13 Lò Đúc
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Phở Thìn 13 Lò Đúc Hai Bà Trưng',
    'Kể về Phở Thìn 13 Lò Đúc ở phường Phạm Đình Hổ quận Hai Bà Trưng: thành lập 1979 bởi ông Nguyễn Trọng Thìn, phở bò tái lăn xào gừng-tỏi đặc trưng, nước dùng đậm đà, nhiều chi nhánh.',
    'Phở Thìn 13 Lò Đúc là quán phở bò nổi tiếng hàng đầu Hà Nội, tọa lạc tại số 13 phố Lò Đúc, phường Phạm Đình Hổ, quận Hai Bà Trưng, mở cửa khoảng 6:00-22:00 hằng ngày, giá 60.000-90.000 VND/bát. Quán do ông Nguyễn Trọng Thìn sáng lập năm 1979, khởi đầu là hàng phở nhỏ ven đường rồi dần phát triển thành thương hiệu. Điểm đặc biệt của Phở Thìn là chỉ phục vụ một món duy nhất: phở bò tái lăn - thịt bò thái mỏng xào qua với gừng và tỏi, nước dùng ninh xương đậm đà hơn các quán phở truyền thống khác, sợi phở tươi mềm. Bát phở Thìn đậm đà, thơm gừng-tỏi, ăn kèm quẩy nóng và tương ớt. Đến nay thương hiệu đã mở rộng nhiều chi nhánh trên phố Lò Đúc, Đinh Tiên Hoàng và Hàng Tre, nhưng cơ sở gốc 13 Lò Đúc vẫn là địa chỉ được thực khách sành ăn tìm đến. Nên đến vào giờ thấp điểm (trước 11h sáng hoặc sau 14h) để tránh xếp hàng.',
    'vi',
    'pho thin, 13 lo duc, hai ba trung, pho bo tai lan, nguyen trong thin, 1979, xao gung toi, pho ha noi, ban dac trung, pho lo duc',
    'https://vietnammm.com/pho-thin-lo-duc/,https://www.dulichvietnam.com.vn/quan-pho-noi-tieng-o-ha-noi.html',
    true,
    NOW()
);

-- EN: Phở Thìn 13 Lò Đúc
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Phở Thìn 13 Lò Đúc Hai Bà Trưng',
    'Tell me about Phở Thìn 13 Lò Đúc in Phạm Đình Hổ Ward, Hai Bà Trưng: founded 1979 by Mr Nguyễn Trọng Thìn, signature stir-fried rare beef phở with ginger-garlic, rich bone broth, multiple branches.',
    'Phở Thìn 13 Lò Đúc is one of Hà Nội most iconic beef phở shops, located at 13 Lò Đúc Street, Phạm Đình Hổ Ward, Hai Bà Trưng District, open approximately 6:00-22:00 daily at 60,000-90,000 VND per bowl. Founded in 1979 by Mr Nguyễn Trọng Thìn as a small street-side stall, it grew into a recognized brand. The defining feature: Phở Thìn serves only one dish, phở bò tái lăn (stir-fried rare beef phở) - thin beef slices quickly wok-fried with ginger and garlic, served over fresh rice noodles in a richer-than-usual bone broth. The bowl is intensely aromatic from the ginger-garlic stir-fry, with chewy noodles and beef that retains its rosy center, accompanied by crispy quẩy (fried dough sticks) and chili sauce. The brand has expanded to multiple branches on Lò Đúc, Đinh Tiên Hoàng, and Hàng Tre streets, but the original 13 Lò Đúc remains the destination for serious phở devotees. Visit during off-peak hours (before 11:00 or after 14:00) to avoid queues.',
    'en',
    'pho thin, 13 lo duc, hai ba trung, stir fried rare beef pho, nguyen trong thin, 1979, ginger garlic, hanoi pho, signature dish, lo duc street',
    'https://vietnammm.com/pho-thin-lo-duc/,https://www.dulichvietnam.com.vn/quan-pho-noi-tieng-o-ha-noi.html',
    true,
    NOW()
);

-- VI: Xôi Bự
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Xôi Bự 61 Lò Đúc Hai Bà Trưng',
    'Kể về Xôi Bự ở 61 Lò Đúc quận Hai Bà Trưng: quán xôi đa dạng (xôi cá rô đồng, xôi chả mực Hạ Long, xôi thịt kho, xôi chim bồ câu), hạt xôi dẻo thơm, giá bình dân từ 15.000-45.000 VND.',
    'Xôi Bự là quán xôi nổi bật trên phố Lò Đúc, tọa lạc tại số 61 Lò Đúc, phường Phạm Đình Hổ, quận Hai Bà Trưng, mở cửa 6:30-22:30 hằng ngày với giá 15.000-45.000 VND/phần. Quán nổi tiếng với hạt xôi nếp dẻo thơm, thực đơn phong phú lên tới hơn 10 loại xôi khác nhau: xôi cá rô đồng (đặc sản chiên giòn rắc lên trên), xôi chả mực Hạ Long, xôi thịt kho tàu thập cẩm, xôi chim bồ câu, xôi chả cua Huế, xôi ruốc giã tay, xôi trứng ruốc, xôi lạp xưởng, xôi gà xé, v.v. Nước chấm pha chế riêng được đánh giá cao, có vị mặn-ngọt chua hài hòa. Quán phục vụ cả sáng lẫn tối, tiện cho dân văn phòng và khách du lịch ở khu Hai Bà Trưng muốn tìm bữa sáng nhanh hoặc ăn đêm. Tên gọi Bự vừa là biệt danh vừa gợi ý phần xôi được đong đầy đặc, nhiều topping.',
    'vi',
    'xoi bu, 61 lo duc, hai ba trung, xoi ca ro dong, xoi cha muc ha long, xoi thit kho, xoi chim bo cau, xoi nep, lo duc, an sang ha noi, xoi re',
    'https://www.greensm.com/vn-vi/news/quan-an-ngon-quan-hai-ba-trung,https://propertyplus.vn/blogs/quan-an-hai-ba-trung-503',
    true,
    NOW()
);

-- EN: Xôi Bự
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Xôi Bự 61 Lò Đúc Hai Bà Trưng',
    'Tell me about Xôi Bự at 61 Lò Đúc Street, Hai Bà Trưng: a sticky-rice specialist with 10+ varieties including fried tilapia, Hạ Long squid-sausage, braised pork, and squab, plus generous portions at 15,000-45,000 VND.',
    'Xôi Bự is a standout sticky-rice (xôi) eatery on Lò Đúc Street, located at 61 Lò Đúc, Phạm Đình Hổ Ward, Hai Bà Trưng District, open 6:30-22:30 daily at 15,000-45,000 VND per portion. Famous for plump, fragrant glutinous rice and a menu of more than 10 varieties: xôi cá rô đồng (crispy-fried tilapia topping, a local signature), xôi chả mực Hạ Long (squid-sausage from the northern coast), xôi thịt kho tàu (braised pork belly), xôi chim bồ câu (squab), xôi chả cua Huế (Huế-style crab-sausage), xôi ruốc giã tay (hand-pounded dried shrimp floss), xôi trứng ruốc, plus lạp xưởng and chicken options. The house-made nước chấm (dipping sauce) is widely praised for its balanced sweet-sour-salty profile. Open from early morning to late evening, the shop serves office workers, students, and tourists in the Hai Bà Trưng area looking for either a quick breakfast or a late-night bite. The name Bự literally means plump or generous, hinting at the hearty portions.',
    'en',
    'xoi bu, 61 lo duc, hai ba trung, fried tilapia xoi, ha long squid sausage, braised pork, squab, sticky rice, lo duc street, hanoi breakfast, budget eats',
    'https://www.greensm.com/vn-vi/news/quan-an-ngon-quan-hai-ba-trung,https://propertyplus.vn/blogs/quan-an-hai-ba-trung-503',
    true,
    NOW()
);

-- VI: Chả rươi Hằng Béo
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Chả rươi Hằng Béo 244 Lò Đúc Hai Bà Trưng',
    'Kể về Chả rươi Hằng Béo ở 244 Lò Đúc quận Hai Bà Trưng: món bún lá chả rươi mùa thu-đông, rươi tươi Hải Phòng, vỏ giòn thơm, ăn kèm rau sống và nước mắm chua ngọt, giá 35.000-65.000 VND.',
    'Chả rươi Hằng Béo là quán chuyên món chả rươi và bún lá chả rươi tại số 244 phố Lò Đúc, phường Đống Mác, quận Hai Bà Trưng, giao lộ Lò Đúc - Trần Khát Chân, mở cửa hai khung giờ 9:30-13:30 và 17:00-20:00, giá 35.000-65.000 VND/phần. Rươi (sandworm/nyam nyam) là loại giun biển đặc sản xuất hiện theo mùa từ tháng 9 đến tháng 3 âm lịch hằng năm, nguyên liệu tươi chủ yếu từ vùng biển Hải Phòng và Quảng Ninh. Chả rươi được làm từ rươi tươi trộn với thịt nạc, miến, hành lá, trứng, gia vị rồi chiên vàng giòn bên ngoài, bên trong vẫn mềm ngọt. Bún lá chả rươi là tô bún tươi ăn kèm chả rươi, rau sống, hành chẻ ngâm giấm, nước mắm chua ngọt. Mùa rươi chính vụ là tháng 9-11 âm lịch, quán thường đông khách và bán hết sớm. Quán tồn tại nhiều năm, là địa chỉ quen thuộc của dân địa phương quanh khu Lò Đúc.',
    'vi',
    'cha ruoi, hang beo, 244 lo duc, hai ba trưng, bun la cha ruoi, ruoi hai phong, mua ruoi thu dong, cha ruoi chien, hai ba trung, lo duc, hai ba trung am thuc',
    'https://www.greensm.com/vn-vi/news/quan-an-ngon-quan-hai-ba-trung,https://propertyplus.vn/blogs/quan-an-hai-ba-trung-503',
    true,
    NOW()
);

-- EN: Chả rươi Hằng Béo
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Chả rươi Hằng Béo 244 Lò Đúc Hai Bà Trưng',
    'Tell me about Chả rươi Hằng Béo at 244 Lò Đúc Street, Hai Bà Trưng: seasonal sandworm patties (chả rươi) from Hải Phòng, fried crispy outside and sweet inside, served with rice vermicelli and sweet-sour fish sauce, 35,000-65,000 VND.',
    'Chả rươi Hằng Béo is a specialty shop for chả rươi (sandworm patties) and bún lá chả rươi at 244 Lò Đúc Street, Đống Mác Ward, Hai Bà Trưng District, at the Lò Đúc - Trần Khát Chân intersection, open 9:30-13:30 and 17:00-20:00 daily at 35,000-65,000 VND per portion. Rươi (a marine polychaete known in English as sandworm) is a seasonal delicacy appearing from the 9th to the 3rd lunar month each year, sourced mainly from the Hải Phòng and Quảng Ninh coasts. The patties are made by mixing fresh rươi with minced pork, glass noodles, scallion, egg, and seasonings, then pan-frying until golden and crispy outside while staying sweet and tender inside. The signature bún lá chả rươi comes as a bowl of cold rice vermicelli topped with the patties, fresh herbs, pickled shallots, and sweet-sour fish sauce. Peak season (9th-11th lunar month) draws long queues and the shop often sells out early. A long-standing local favourite along the Lò Đúc food corridor.',
    'en',
    'cha ruoi, hang beo, 244 lo duc, hai ba trung, sandworm patty, hai phong seasonal, autumn winter, crispy fried, rice vermicelli, fish sauce, lo duc street',
    'https://www.greensm.com/vn-vi/news/quan-an-ngon-quan-hai-ba-trung,https://propertyplus.vn/blogs/quan-an-hai-ba-trung-503',
    true,
    NOW()
);

-- VI: Bún Chả 38 Mai Hắc Đế
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Bún Chả 38 Mai Hắc Đế Hai Bà Trưng',
    'Kể về quán Bún Chả 38 Mai Hắc Đế ở phường Bùi Thị Xuân quận Hai Bà Trưng: quán bún chả địa phương nổi tiếng, mở cửa theo khung trưa 9:30-15:00, giá ~50.000 VND/phần, nướng chả trên than.',
    'Bún Chả 38 là quán bún chả địa phương lâu năm tại số 38 phố Mai Hắc Đế, phường Bùi Thị Xuân, quận Hai Bà Trưng, mở cửa 9:30-15:00 hằng ngày, giá khoảng 50.000 VND/phần. Quán nằm trên con phố Mai Hắc Đế sầm uất gần khu phố cổ, đối diện nhiều quán cà phê và cửa hàng thời trang, là điểm ăn trưa quen thuộc của dân văn phòng khu Bùi Thị Xuân và khách du lịch. Bún chả ở đây theo công thức Hà Nội chuẩn: thịt ba chỉ nướng trên than hoa sém cạnh bên ngoài, chả viên nướng tròn đều vàng ươm, nước chấm pha mắm nguyên chất với đường, chanh, tỏi, ớt cân bằng vị chua-ngọt-mặn, ăn kèm bún tươi, rau sống (xà lách, húng, mùi, kinh giới) và đu đủ xanh bào sợi. Quán không có menu online, đánh giá Google 4,2/5 (125 lượt), phục vụ nhanh và giá cả hợp lý.',
    'vi',
    'bun cha 38, mai hac de, hai ba trung, bun cha ha noi, thi nuong than, cha vien, nuoc mam chua ngot, bui thi xuan, quan bun cha trua',
    'https://bloganchoi.com/quan-bun-cha-ngon-tai-ha-noi/,https://kamereo.vn/blog/vi/bun-cha-ha-noi/',
    true,
    NOW()
);

-- EN: Bún Chả 38 Mai Hắc Đế
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Bún Chả 38 Mai Hắc Đế Hai Bà Trưng',
    'Tell me about Bún Chả 38 at 38 Mai Hắc Đế Street, Bùi Thị Xuân Ward, Hai Bà Trưng: a long-standing local grilled-pork-with-noodles shop open 9:30-15:00 at about 50,000 VND per portion, charcoal-grilled pork patties and belly.',
    'Bún Chả 38 is a long-standing local bún chả (grilled-pork noodle) shop at 38 Mai Hắc Đế Street, Bùi Thị Xuân Ward, Hai Bà Trưng District, open 9:30-15:00 daily at around 50,000 VND per portion. Set on the bustling Mai Hắc Đế corridor just outside the Old Quarter, the shop is a familiar lunch stop for office workers in the Bùi Thị Xuân area and tourists exploring the neighbourhood. The bún chả follows the classic Hà Nội formula: pork belly slices and meatballs charcoal-grilled until smoky at the edges, served over cold rice vermicelli with a balance of fish sauce, sugar, lime, garlic, and chili in the dipping broth, plus fresh herbs (lettuce, mint, cilantro, perilla) and shredded green papaya. The shop has no online menu but holds a Google rating of 4.2/5 (125 reviews) for quick service and good value.',
    'en',
    'bun cha 38, mai hac de, hai ba trung, grilled pork noodles, charcoal pork, pork patty, fish sauce dip, bui thi xuan, lunch spot',
    'https://bloganchoi.com/quan-bun-cha-ngon-tai-ha-noi/,https://kamereo.vn/blog/vi/bun-cha-ha-noi/',
    true,
    NOW()
);

-- VI: Cơm gà 123
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Cơm gà 123 55 Huế Hai Bà Trưng',
    'Kể về Cơm gà 123 ở 55 phố Huế quận Hai Bà Trưng: quán cơm gà Hải Nam kiểu Hong Kong, gà tươi xé phay với cơm chiên vàng, giá 80.000-150.000 VND/người, phục vụ trưa và tối.',
    'Cơm gà 123 là quán cơm gà nổi tiếng tại số 55 phố Huế, phường Bùi Thị Xuân, quận Hai Bà Trưng, giá 80.000-150.000 VND/người. Quán theo phong cách cơm gà Hải Nam (Hainanese chicken rice) phiên bản Hà Nội, tương tự kiểu Hong Kong/Singapore: gà tươi được luộc hoặc quay đến khi da vàng ươm, thịt xé phay rồi xếp lên bát cơm trắng (hoặc cơm chiên vàng thơm dầu hào), chan nước sốt gừng-tiêu-xì dầu, ăn kèm dưa leo thái mỏng, hành lá phi và một bát súp nhỏ. Quán cũng phục vụ cơm chiên Dương Châu, mì xào giòn, gà quay và vài món nhẹ khác cho bữa trưa-tối. Nằm trên phố Huế, con phố dài nối từ Hồ Gươm ra phía nam tới ga Hà Nội, quán thu hút cả dân văn phòng khu Hai Bà Trưng lẫn khách du lịch muốn đổi vị cơm Việt Nam. Không gian sạch sẽ, phục vụ nhanh, giá cả hợp lý cho một bữa no.',
    'vi',
    'com ga 123, 55 pho hue, hai ba trung, com ga hai nam, hainanese chicken rice, ga xe phay, com chien vang, hai ba trung trua, com ga hong kong',
    'https://propertyplus.vn/blogs/quan-an-hai-ba-trung-503,https://www.greensm.com/vn-vi/news/quan-an-ngon-quan-hai-ba-trung',
    true,
    NOW()
);

-- EN: Cơm gà 123
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Cơm gà 123 55 Huế Hai Bà Trưng',
    'Tell me about Cơm gà 123 at 55 Huế Street, Bùi Thị Xuân Ward, Hai Bà Trưng: a Hainanese-style chicken rice shop (Hong Kong/Singapore style), poached-shredded chicken over fragrant fried rice, 80,000-150,000 VND per portion, lunch and dinner service.',
    'Cơm gà 123 is a popular Hainanese-style chicken rice shop at 55 Huế Street, Bùi Thị Xuân Ward, Hai Bà Trưng District, priced at 80,000-150,000 VND per portion. The shop follows the Hải Nam (Hainanese) chicken-rice tradition made famous in Hong Kong and Singapore: a fresh chicken is poached or roasted until the skin turns golden, the meat hand-shredded and served over a bowl of steamed jasmine rice (or fragrant yangzhou-style fried rice), drizzled with a ginger-soy-sesame sauce, accompanied by sliced cucumber, crispy fried shallots, and a small cup of clear broth. The menu also includes Dương Châu fried rice, crispy fried noodles, roast duck, and a few lighter dishes for lunch and dinner. Sitting on Huế Street - a long boulevard that runs from Hoàn Kiếm Lake south to Hà Nội Railway Station - the restaurant draws both Hai Bà Trưng office workers and tourists looking to vary from Vietnamese staples. Clean setting, fast service, fair value for a filling meal.',
    'en',
    'com ga 123, 55 hue, hai ba trung, hainanese chicken rice, hong kong style, shredded chicken, yangzhou fried rice, ginger soy sauce, huế street, lunch dinner',
    'https://propertyplus.vn/blogs/quan-an-hai-ba-trung-503,https://www.greensm.com/vn-vi/news/quan-an-ngon-quan-hai-ba-trung',
    true,
    NOW()
);

-- VI: Vua chả cá
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Vua chả cá 76A Mai Hắc Đế Hai Bà Trưng',
    'Kể về Vua chả cá ở 76A Mai Hắc Đế quận Hai Bà Trưng: chuỗi chả cá Lã Vọng-style với phi-lê cá lăng nướng nghệ, 11 chi nhánh khắp Hà Nội, giá 150.000-250.000 VND/người, phục vụ bia hơi.',
    'Vua chả cá là chuỗi nhà hàng chuyên chả cá Lã Vọng-style lớn nhất Hà Nội, với 11 chi nhánh rải khắp thành phố; cơ sở tại số 76A Mai Hắc Đế, phường Bùi Thị Xuân, quận Hai Bà Trưng, mở cửa trưa-tối, giá 150.000-250.000 VND/người. Thực đơn tập trung vào món chả cá phi-lê cá lăng (hemibagrus) ướp nghệ, riềng, mẻ, hạt tiêu và mắm tôm, nướng trên than củi rồi trút vào chảo mỡ sôi tại bàn cùng hành hoa và thìa là. Thực khách ăn kèm bún tươi, bánh đa nướng, lạc rang, dọc hành chẻ ngâm giấm, mắm tôm pha chanh-ớt. Khác với Chả Cá Lã Vọng gốc (chỉ phục vụ một món), Vua chả cá mở rộng thực đơn với các món cá nước ngọt khác và đồ uống (bia hơi, rượu nếp), phù hợp cho bữa tiệc nhóm. Chuỗi được đặt tên Vua chả cá vì tham vọng trở thành thương hiệu chả cá số một Hà Nội, với giá mềm hơn quán gốc 14 Chả Cá.',
    'vi',
    'vua cha ca, 76a mai hac de, hai ba trung, cha ca la vong style, phi le ca lang, nuoc nghe, 11 chi nhanh, hai ba trung, an nhom, bia hoi',
    'https://www.greensm.com/vn-vi/news/quan-an-ngon-quan-hai-ba-trung,https://propertyplus.vn/blogs/quan-an-hai-ba-trung-503',
    true,
    NOW()
);

-- EN: Vua chả cá
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Vua chả cá 76A Mai Hắc Đế Hai Bà Trưng',
    'Tell me about Vua chả cá at 76A Mai Hắc Đế, Hai Bà Trưng: Hà Nội largest chả cá Lã Vọng-style chain with 11 branches, turmeric-marinated hemibagrus catfish wok-fried tableside, 150,000-250,000 VND per person, bia hơi available.',
    'Vua chả cá is Hà Nội largest chả cá Lã Vọng-style restaurant chain, with 11 branches citywide; the location at 76A Mai Hắc Đế, Bùi Thị Xuân Ward, Hai Bà Trưng District, serves lunch and dinner at 150,000-250,000 VND per person. The menu focuses on turmeric-marinated hemibagrus (cá lăng) fillets, charcoal-grilled then tossed in a sizzling pan of fat with dill and spring onions at the table, eaten with rice vermicelli, grilled rice crackers, roasted peanuts, pickled shallots, and the pungent shrimp-paste dipping sauce (mắm tôm) spiked with lime and chili. Unlike the original Chả Cá Lã Vọng at 14 Chả Cá Street (which serves only the single dish), Vua chả cá also offers other freshwater fish preparations, fried rice, and a full drinks menu including bia hơi and rượu nếp, making it suitable for group dinners. The chain is named Vua chả cá (King of chả cá) with the ambition of becoming Hà Nội dominant chả cá brand, and prices are noticeably softer than the heritage restaurant.',
    'en',
    'vua cha ca, 76a mai hac de, hai ba trung, cha ca la vong chain, 11 branches, turmeric catfish, tableside wok, 150k 250k vnd, bia hoi, group dinner',
    'https://www.greensm.com/vn-vi/news/quan-an-ngon-quan-hai-ba-trung,https://propertyplus.vn/blogs/quan-an-hai-ba-trung-503',
    true,
    NOW()
);

COMMIT;

SELECT category, language, count(*) AS n
FROM hanoi_knowledge
WHERE category = 'food'
GROUP BY category, language
ORDER BY language;
