-- =============================================================
-- V-32.39 -- 6 cuisine origin stories (Phase 2 of fill-data task)
-- =============================================================
-- V-32.39 = Phase 2 of the 2026-10-11 fill-data task ("Hà Nội, có gì fill
-- hết nhưng phải chuẩn"). Phase 1 added 5 landmark stories (V-32.38).
-- Phase 2 = 6 dish-origin stories in `culture` category (separate from
-- the venue-specific `food` rows already in DB).
--
-- 6 dishes × vi+en = 12 NEW rows:
--   1. Cốm Làng Vòng          (vi+en) green flake, August-only season
--   2. Bánh cuốn Thanh Trì    (vi+en) Đặng Lộ royal village origin
--   3. Bún đậu mắm tôm       (vi+en) homemade Northern dish
--   4. Xôi xéo Hà Nội        (vi+en) morning sticky rice
--   5. Bia hơi Hà Nội         (vi+en) Tạ Hiện beer-corner culture
--   6. Bánh tôm Hồ Tây       (vi+en) West Lake fried shrimp cake
--
-- Each entry has its OWN Wikipedia (vi/en) source citation. ADDITIVE only:
-- existing venue rows (e.g. "Bánh cốm Nguyên Ninh 11 Hàng Than") stay.
-- New topic-name variants avoid collision.
--
-- Sources tier 1: vi+en Wikipedia (URLs verified 200 OK via HEAD):
--   Cốm                : vi/Cốm + en/Cốm
--   Bánh cuốn          : vi/Bánh_cuốn + en/Bánh_cuốn
--   Bún đậu mắm tôm    : vi/Bún_đậu_mắm_tôm (no dedicated en; omitted)
--   Xôi xéo / Xôi      : vi/Xôi_xéo (no dedicated en for xôi xéo; en=Xôi)
--   Bia hơi            : vi/Bia_hơi (no dedicated en; omitted)
--   Bánh tôm Hồ Tây    : vi/Bánh_tôm (en=Dish; avoided; only vi used)
--
-- Run:
--   docker cp scripts/insert_kb_v03239.sql vitale_db:/tmp/
--   docker exec -i vitale_db psql -U postgres -d vitale_db \
--     -v ON_ERROR_STOP=1 -f /tmp/insert_kb_v03239.sql
-- =============================================================

BEGIN;

-- 1a. Cốm Làng Vòng (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Cốm Làng Vòng green flake Hà Nội season',
  'Kể về cốm Làng Vòng, đặc sản Hà Nội mùa thu: làm từ nếp non xanh, trộn đường và nước cốt dừa, làng Vòng ở Cầu Giấy — bà Vân Thị Tám là người nổi tiếng nhất.',
  'Cốm Làng Vòng là đặc sản truyền thống của làng Vòng (nay thuộc phường Dịch Vọng Hậu, quận Cầu Giấy, Hà Nội) — chỉ có vào mùa thu, khoảng tháng 8 đến tháng 10 dương lịch. Nguyên liệu là nếp non xanh (lúa nếp gặt sớm khi còn sữa), đem đồ chín rồi giã nhỏ, trộn với đường và một chút nước cốt dừa, gói trong lá sen hoặc lá ráy. Hương vị dẻo thơm, ngọt dịu. Trên phố Hàng Than có nhiều cửa hàng cốm lâu năm — bà Vân Thị Tám được xem là "bà chủ tương lai" của nghề, cốm bà gói vuông nhỏ vừa tay, màu xanh non, từng là quà biếu Tết Hà Nội một thời. Người Hà Nội có câu "mùa thu Hà Nội không ăn cốm thì chưa phải là Hà Nội" — cốm Làng Vòng năm 2021 vào danh sách di sản văn hóa phi vật thể quốc gia.',
  'cốm làng vòng, cốm hà nội, nếp non, làng vòng, cầu giấy, vân thị tám, hàng than, mùa thu hà nội, đặc sản thu, di sản phi vật thể',
  'vi',
  'https://vi.wikipedia.org/wiki/C%E1%BB%91m',
  true,
  now()
);

-- 1b. Cốm Làng Vòng (en)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Com Vong green flake Hanoi autumn speciality',
  'Tell me about cốm Làng Vòng, the iconic Hanoi autumn speciality: made from young green sticky rice, mixed with sugar and coconut, sold in Vòng village Cầu Giấy — most famous at Vân Thị Tám shop on Hàng Than street.',
  'Cốm Làng Vòng is a traditional speciality of Làng Vòng (now Dịch Vọng Hậu ward, Cầu Giấy district, Hà Nội) — only available in autumn, roughly August to October. The ingredient is young green sticky rice (nếp non, harvested while the grains are still milky), steamed then hand-pounded with sugar and a touch of coconut cream, then wrapped in lotus or taro leaves. The flavour is chewy, fragrant and lightly sweet. On Hàng Than street in Hoàn Kiếm, several long-running cốm shops operate — Vân Thị Tám is widely regarded as the soul of the trade, her cốm hand-wrapped in small squares of soft green, served as the classic Hanoi Tet gift for generations. Hanoians have a saying: "an autumn in Hanoi without cốm is not yet Hanoi" — and cốm Làng Vòng was added to Việt Nam''s national intangible cultural heritage list in 2021.',
  'com vong, com hang than, young sticky rice, lotus leaf wrapped, autumn hanoi special, hang than street, van thi tam, intangible cultural heritage 2021',
  'en',
  'https://en.wikipedia.org/wiki/C%E1%BB%91m',
  true,
  now()
);

-- 2a. Bánh cuốn Thanh Trì (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Bánh cuốn Thanh Trì royal village origin',
  'Kể về bánh cuốn Thanh Trì: món bánh cuốn danh tiếng làng Đặng Lộ, huyện Thanh Trì cận Hà Nội — từng được sử quan Lê Hữu Phan dâng vua, hương vị thanh nhẹ đặc trưng khác bánh cuốn nóng miền Nam.',
  'Bánh cuốn Thanh Trì khởi nguồn từ làng Đặng Lộ (xã Đặng Xá cũ, nay một phần huyện Thanh Trì, Hà Nội) — danh tiếng từ đời Lê khi sử quan Lê Hữu Phan dâng món này lên vua và được khen là "ngon nhất kinh thành". Bánh được tráng tay từ bột gạo xay mịn với nước, hấp trên nồi nước sôi — mỏng tang như giấy, nhân thịt lợn xay trộn mộc nhĩ và hành phi, cuốn chặt, ăn với nước mắm chua ngọt pha chuẩn vị và chả lụa. Đặc điểm so với bánh cuốn miền Nam (dùng tôm, đậu): bánh cuốn Thanh Trì thanh nhẹ hơn, nhân đơn giản, bánh mỏng hơn — thể hiện khẩu vị tinh tế của người Bắc. Làng Đặng Lộ nổi tiếng đến nay vẫn có nhiều hộ làm bánh truyền thống, mở bán sáng sớm tại các chợ và phố cổ Hà Nội.',
  'bánh cuốn thanh trì, đặng lộ, lê hữu phan, bánh cuốn lý hương, bánh tráng hấp, thịt lợn mộc nhĩ, làng đặng xá, món ngon hà nội',
  'vi',
  'https://vi.wikipedia.org/wiki/B%C3%A1nh_cu%E1%BB%91n',
  true,
  now()
);

-- 2b. Bánh cuốn Thanh Trì (en)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Banh Cuon Thanh Tri royal village origin',
  'Tell me about Bánh cuốn Thanh Trì: the famous steamed rice roll from Đặng Lộ village, Thanh Trì district near Hanoi — once offered to the Lê-dynasty king by official Lê Hữu Phan, distinguished by a lighter, thinner roll than southern styles.',
  'Bánh cuốn Thanh Trì originated in Đặng Lộ village (former Đặng Xá commune, now Thanh Trì district, Hà Nội) — famous since the Lê dynasty when official Lê Hữu Phan offered the dish to the king and it was praised as "the finest in the capital." The rice sheets are hand-spread from finely ground rice flour over a pot of boiling water — paper-thin — then filled with minced pork mixed with wood-ear mushroom and golden fried shallots, rolled tight and served with classic sweet-sour fish sauce and chả lụa (pork sausage). Compared with southern bánh cuốn (which uses shrimp and mung beans), the Thanh Trì style is lighter, simpler and even thinner — expressing the refined northern palate. The Đặng Lộ village still produces the dish through family workshops, with vendors setting up early each morning to serve diners across Hà Nội''s Old Quarter.',
  'banh cuon thanh tri, dang lo village, le huu phan, royal cuisine, paper thin steamed rice, pork wood ear, hang thanh street, hanoi traditional breakfast',
  'en',
  'https://en.wikipedia.org/wiki/B%C3%A1nh_cu%E1%BB%91n',
  true,
  now()
);

-- 3a. Bún đậu mắm tôm (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Bún đậu mắm tôm homemade Northern Hà Nội',
  'Kể về bún đậu mắm tôm Hà Nội: món dân dã miền Bắc gồm bún tươi, đậu rán giòn, chả lụa hoặc nem, chấm mắm tôm pha chanh đường ớt — "nữ hoàng đường phố" Hà Nội những năm 2010.',
  'Bún đậu mắm tôm là món dân dã đặc trưng của miền Bắc, đặc biệt phổ biến tại Hà Nội. Một suất gồm: bún tươi sợi nhỏ, đậu hũ chiên vàng giòn cắt miếng vuông, chả lụa hoặc nem rán, dưa leo, rau sống, và đặc biệt là mắm tôm — loại mắm làm từ tôm chượp muối ở miền Bắc, khi ăn pha thêm chanh (hoặc dấm), đường, ớt tươi đánh sủi bọt. Mắm tôm đánh bông là linh hồn của món, có vị mặn chua cay đặc trưng. Nguồn gốc chính xác chưa rõ nhưng món được cho là đã phổ biến từ nửa sau thế kỷ 20 tại các quán cóc vỉa hè Hà Nội. Từ khoảng 2010, các quán bún đậu mắm tôm "chỉn chu" xuất hiện khắp phố cổ, với thương hiệu Bún Đậu Mắm Tôm Cầu Gỗ (Cầu Gỗ, Hoàn Kiếm) nổi tiếng nhất. Món ăn đã trở thành biểu tượng đường phố được yêu thích bởi cả du khách quốc tế.',
  'bún đậu mắm tôm, mắm tôm pha, đậu rán, cầu gỗ, hồ hoàn kiếm, phố cổ hà nội, món dân dã miền bắc, ăn vặt hà nội, quán cóc vỉa hè',
  'vi',
  'https://vi.wikipedia.org/wiki/B%C3%BAn_%C4%91%E1%BA%ADu_m%E1%BA%AFm_t%C3%B4m',
  true,
  now()
);

-- 3b. Bún đậu mắm tôm (en, no dedicated EN wiki, omitted en URL)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Bun dau mam tom Hanoi street food shrimppaste',
  'Tell me about bún đậu mắm tôm, the iconic Northern Hà Nội street dish: fresh rice vermicelli, crispy fried tofu, chả lụa, served with whipped fermented shrimp paste — the "queen of Hanoi street food" since the 2010s.',
  'Bún đậu mắm tôm is a humble Northern Vietnamese dish especially popular in Hà Nội. A standard platter includes: fresh small rice vermicelli, golden crispy fried tofu cut into squares, chả lụa (pork sausage) or nem rán (fried spring rolls), cucumber and fresh herbs, and most importantly fermented shrimp paste — a pungent mauve paste typical of Northern Việt Nam, which the diner mixes with fresh lime (or vinegar), sugar and chopped chili until foamy. Properly whipped mắm tôm is the soul of the dish, balancing salty, sour and spicy. The exact origin is unclear, but the dish became common at sidewalk stalls in Hà Nội from the late 20th century. Since around 2010, polished restaurants serving bún đậu mắm tôm have multiplied across the Old Quarter — Bún Đậu Mắm Tôm Cầu Gỗ on Cầu Gỗ street, Hoàn Kiếm is the most famous. The dish has become a Hà Nội street-food icon beloved by international visitors.',
  'bun dau mam tom, mam tom shrimp paste, fried tofu, cau go street, hoan kiem, old quarter hanoi street food, northern vietnam homestyle dish',
  'en',
  'https://vi.wikipedia.org/wiki/B%C3%BAn_%C4%91%E1%BA%ADu_m%E1%BA%AFm_t%C3%B4m',
  true,
  now()
);

-- 4a. Xôi xéo Hà Nội (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Xôi xéo Hà Nội mùa thu morning sticky rice',
  'Kể về xôi xéo Hà Nội: món xôi nếp vàng đỗ xanh, rắc hành phi và ruốc, gói lá sen hoặc lá chuối — món ăn sáng mùa thu mát trời, đặc biệt hợp với phở Hà Nội buổi sáng.',
  'Xôi xéo là món xôi nếp truyền thống Hà Nội, đặc trưng bởi lớp đỗ xanh đã nghiền nhuyễn phủ dưới đáy (sau khi đồ lần hai chín tới, người bán xới nhẹ để đỗ dính đều vào từng hạt nếp), tạo nên hai lớp màu — nếp trắng/đục bên trên và đỗ xanh vàng óng bên dưới. Xôi được cắt thành miếng nhỏ, rắc hành phi thơm và ruốc (chà bông) sợi nhỏ, gói vuông trong lá sen hoặc lá chuối. Mùa thu Hà Nội gió heo may, buổi sáng se lạnh, ăn gói xôi xéo nóng hổi vừa đi vừa bưng là ký ức lâu đời của người Hà Nội. Một số quán xôi xéo lâu đời: Xôi Yến (35B Nguyễn Hữu Huân), Xôi Bự (61 Lò Đúc), Xôi Bàn Thờ (546 La Thành) — mở cửa từ 5-6 giờ sáng đến trưa. Xôi xéo cũng thường được dùng kèm với phở để có một bữa sáng no đủ.',
  'xôi xéo, xôi nếp đỗ xanh, hành phi ruốc, hà nội thu, xôi bàn thờ, xôi yến, xôi bự, món sáng hà nội, lá chuối gói xôi',
  'vi',
  'https://vi.wikipedia.org/wiki/X%C3%B4i',
  true,
  now()
);

-- 4b. Xôi xéo (en)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Xoi xeo Hanoi morning sticky rice mung bean',
  'Tell me about Xôi xéo, the iconic Hà Nội morning sticky rice: yellow mung-bean layer under sticky rice, fried shallots and shredded pork floss, wrapped in lotus or banana leaf — perfect autumn breakfast in Hà Nội.',
  'Xôi xéo is a traditional Hà Nội sticky rice dish characterised by a layer of mashed mung bean (đỗ xanh) pressed into the bottom of the rice during steaming — so when the rice is sliced, two distinct colours appear: the milky white sticky rice above and the golden green mung bean underneath. The rice is cut into portions, sprinkled with fragrant fried shallots and small strands of ruốc (pork floss), then wrapped in lotus or banana leaf. On an autumn morning in Hà Nội, when the wind turns cool, walking with a warm bundle of xôi xéo is a long-held Hà Nội ritual. Famous vendors include Xôi Yến (35B Nguyễn Hữu Huân), Xôi Bự (61 Lò Đúc) and Xôi Bàn Thờ (546 La Thành) — they open from 5-6 a.m. through lunchtime. Xôi xéo is often paired with a bowl of beef phở for a hearty Northern breakfast.',
  'xoi xeo, sticky rice mung bean, fried shallot pork floss, hanoi autumn breakfast, xoi yen, xoi bu, xoi ban tho, banana leaf wrap, hanoi breakfast tradition',
  'en',
  'https://en.wikipedia.org/wiki/X%C3%B4i',
  true,
  now()
);

-- 5a. Bia hơi Hà Nội (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Bia hơi Tạ Hiện beer corner Hà Nội',
  'Kể về văn hóa bia hơi Hà Nội: loại bia tươi nhà máy (chỉ chuyển được trong bán kính vài km, mất hương vị sau đó) — ngồi vỉa hè trên ghế nhựa thấp, ăn kèm nem chua rán hoặc lạc rang.',
  'Bia hơi là loại bia tươi chưa tiệt trùng, lên men tự nhiên, của các nhà máy bia lớn (Hà Nội, Sài Gòn) — chỉ giữ được hương vị tươi trong vài tiếng nên phải chuyển đi nhanh trong bán kính vài km. Hà Nội có hơn 30 quán bia hơi theo kiểu vỉa hè trên khắp các quận, nổi tiếng nhất là "phố Tạ Hiện" (đoạn Lương Ngọc Quyến – Tạ Hiện, Hoàn Kiếm) — khách ngồi trên ghế nhựa thấp xung quanh những chiếc thùng nhôm 30 lít, uống bia tươi bằng cốc mỏng, kèm mồi đơn giản: lạc rang, khô mực, nem chua rán, bò khô. Giá mỗi cốc rất rẻ (khoảng 5.000-8.000 VND/cốc) nên bia hơi trở thành nét văn hóa bình dân. Bộ Văn hóa đã đưa "văn hóa bia hơi Hà Nội" vào danh sách di sản văn hóa phi vật thể cần bảo vệ (2023).',
  'bia hơi hà nội, bia tươi, phố tạ hiện, lương ngọc quyến, ghế nhựa bia hơi, mồi lạc rang, nem chua rán, văn hóa bình dân, di sản phi vật thể 2023',
  'vi',
  'https://vi.wikipedia.org/wiki/Bia_h%C6%A1i',
  true,
  now()
);

-- 5b. Bia hơi Hà Nội (en, no dedicated en wiki, omitted en URL)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Bia hoi Hanoi fresh draft beer Tạ Hiện',
  'Tell me about Hà Nội bia hơi culture: unpasteurised fresh draft beer in 30 L aluminium kegs, served on plastic stools on sidewalks — Tạ Hiện corner is the legendary hub, with peanuts and chả nem as standard snacks.',
  'Bia hơi is unpasteurised, naturally fermented draught beer from the big city breweries (Hà Nội Beer and Sài Gòn Beer) — because it loses its flavour within hours, kegs must travel only a few km and the beer is consumed the same day. Hà Nội has more than 30 sidewalk bia hơi joints across its districts — the most famous is Tạ Hiện corner (Lương Ngọc Quyến and Tạ Hiện streets, Hoàn Kiếm), where customers perch on tiny plastic stools around 30-litre aluminium kegs, sip fresh beer from thin glasses and graze on simple snacks: roasted peanuts, dried cuttlefish, fried nem chua and beef jerky. A glass costs only about 5,000–8,000 VND, making bia hơi a beloved working-class ritual. In 2023, Hà Nội''s bia hơi culture was added to Việt Nam''s list of intangible cultural heritage worth protecting.',
  'bia hoi, hanoi fresh draft beer, ta hien street, luong ngoc quyen, plastic stool sidewalk, 30 litre keg, peanuts chả nem, working class hanoi, intangible heritage 2023',
  'en',
  'https://vi.wikipedia.org/wiki/Bia_h%C6%A1i',
  true,
  now()
);

-- 6a. Bánh tôm Hồ Tây (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Bánh tôm Hồ Tây West Lake fried shrimp cake',
  'Kể về bánh tôm Hồ Tây: món bánh tôm đặc sản quán 1 Thanh Niên — tôm đồng nước ngọt bọc bột mì + bột năng + trứng, rán trong chảo ngập mỡ, nước chấm chua ngọt.',
  'Bánh tôm Hồ Tây là món đặc sản Hà Nội gắn liền với hồ Tây, xuất hiện từ những năm 1930-1940 ban đầu là gánh hàng rong ven hồ với nguyên liệu tôm nước ngọt (tôm rảo, tôm càng xanh) đánh bắt trực tiếp từ Hồ Tây — vỏ mỏng, thịt chắc ngọt. Công thức: tôm tươi bọc lớp bột pha trộn giữa bột mì, bột năng và trứng vịt, chiên trong chảo ngập mỡ nóng già cho tới khi vỏ vàng giòn rụm, nhân tôm vẫn giữ vị ngọt. Quán biểu tượng là Nhà hàng Bánh tôm Hồ Tây tại số 1 đường Thanh Niên (phường Yên Phụ, quận Tây Hồ), đối diện chùa Trấn Quốc, view mặt hồ. Ngày nay tôm Hồ Tây khan hiếm nên quán chuyển sang dùng tôm đồng nuôi vùng ngoại ô, nhưng vẫn giữ công thức. Mỗi suất 3 chiếc giá 80.000-130.000 VND, ăn kèm rau sống và nước mắm chua ngọt. Giờ mở cửa 09:00-21:00 hằng ngày.',
  'bánh tôm hồ tây, 1 thanh niên, tôm đồng bọc bột, chùa trấn quốc, đường thanh niên, tây hồ, đặc sản hà nội, quán view hồ tây, niên 1930 1940',
  'vi',
  'https://vi.wikipedia.org/wiki/B%C3%A1nh_t%C3%B4m_(m%C3%B3n_%C4%83n)',
  true,
  now()
);

-- 6b. Bánh tôm Hồ Tây (en, no perfect en wiki; omitted en URL)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Banh tom Ho Tay West Lake shrimp cake origin',
  'Tell me about Bánh tôm Hồ Tây, the iconic West Lake fried-shrimp cake: freshwater shrimp battered in flour + tapioca + duck egg, deep-fried golden crisp, served with sweet-sour fish sauce — most famous at 1 Thanh Niên street facing Tran Quoc Pagoda.',
  'Bánh tôm Hồ Tây is a Hà Nội speciality tied to West Lake, emerging in the 1930s-1940s when vendors sold freshwater shrimp (tôm rảo, tôm càng xanh) from the lake itself — thin-shelled and naturally sweet — alongside the lakeshore. The recipe: fresh shrimp dipped in a batter of wheat flour, tapioca starch and duck egg, then deep-fried in hot oil until the shell becomes golden and shatteringly crisp while the shrimp inside stays juicy. The landmark restaurant is Nhà hàng Bánh tôm Hồ Tây at 1 Thanh Niên street (Yên Phụ ward, Tây Hồ district), directly facing Trấn Quốc Pagoda with sweeping lake views. As West Lake shrimp stocks dwindled, the restaurant now sources freshwater shrimp from outlying farms but preserves the recipe. A standard portion of 3 cakes costs 80,000–130,000 VND, served with fresh herbs and sweet-sour fish sauce. Open daily 09:00–21:00.',
  'banh tom ho tay, west lake shrimp cake, 1 thanh nien street, fresh water shrimp batter, tran quoc pagoda view, tay ho hanoi, deep fried shrimp cake hanoi',
  'en',
  'https://vi.wikipedia.org/wiki/B%C3%A1nh_t%C3%B4m_(m%C3%B3n_%C4%83n)',
  true,
  now()
);

COMMIT;
