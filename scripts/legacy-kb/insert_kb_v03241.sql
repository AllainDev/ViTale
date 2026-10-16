-- =============================================================
-- V-32.41 -- 6 culture-row fills (Phase 4 of fill-data task)
-- =============================================================
-- V-32.41 = Phase 4 of the 2026-10-11 fill-data task. Phase 4 fills
-- thinly covered 'culture' category with 6 craft-village / dish-origin
-- stories (12 new rows total = 6 entries × vi+en pairs) inside Hà Nội
-- scope. Most canonical craft villages missing from KB entirely.
--
-- 6 entries × vi+en = 12 NEW rows:
--   1. Làng gốm Bát Tràng + Bat Trang pottery   (Gia Lâm district)
--   2. Làng lụa Vạn Phúc + Van Phuc silk       (Hà Đông district)
--   3. Làng đúc đồng Ngũ Xã + bronze Ngũ Xã  (Hoàn Kiếm district)
--   4. Hoa đào Nhật Tân Tết + Nhat Tan peach (Tây Hồ district)
--   5. Bún riêu cua Hà Nội + Bun rieu soup   (street dish)
--   6. Chè Hà Nội đỗ đỏ + Hanoi sweet soup   (dessert soup)
--
-- Sources tier 1 (verified 200 OK via HEAD):
--   Bát Tràng     : vi vi/wiki/Làng_gốm_Bát_Tràng (en only got 404)
--   Lụa Vạn Phúc  : vi/wiki/Lụa_Vạn_Phúc (no en)
--   Ngũ Xã        : vi/wiki/Ngũ_Xã (no en)
--   Nhật Tân Tết  : vi/wiki/Hoa_đào (no Nhật Tân dedicated)
--   Bún riêu      : vi+en wiki/Bún_riêu / wiki/Bun_rieu
--   Chè           : vi/wiki/Chè (no en dedicated)
--
-- Run:
--   docker cp scripts/insert_kb_v03241.sql vitale_db:/tmp/
--   docker exec -i vitale_db psql -U postgres -d vitale_db \
--     -v ON_ERROR_STOP=1 -f /tmp/insert_kb_v03241.sql
-- =============================================================

BEGIN;

-- 1a. Làng gốm Bát Tràng (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Làng gốm Bát Tràng 500 năm tuổi',
  'Kể về làng gốm Bát Tràng ở Gia Lâm cận Hà Nội: lịch sử 500 năm từ Lê Thánh Tông (1470), sản phẩm men ngọc nổi tiếng, và trải nghiệm làm gốm với du khách.',
  'Làng gốm Bát Tràng thuộc xã Bát Tràng, huyện Gia Lâm, Hà Nội, nằm bên bờ sông Hồng — đối diện phố cổ Hà Nội. Theo truyền thuyết, nghề gốm Bát Tràng được một số thợ gốm Trung Hoa mang truyền vào đời Lê Thánh Tông (khoảng 1470), đến nay đã hơn 500 năm. Sản phẩm truyền thống nổi tiếng: gốm men ngọc (xanh, trắng), gốm hoa lam, gốm giả cổ. Trải thăng trầm cùng đất nước, làng đã có thời bị xao lãng, sau 1986 mở cửa du lịch làng nghề — nay đón hàng triệu khách/năm tham quan và trải nghiệm làm gốm với các nghệ nhân. Đến Bát Tràng, du khách có thể đi bộ qua các xưởng gốm nhỏ ven sông, học vuốt tay trên bàn xoay, mua ấm chén, tượng, và đồ thờ về nhà.',
  'bát tràng, gốm bát tràng, làng nghề hà nội, gia lâm, men ngọc, gốm hoa lam, thợ gốm trung hoa, lê thánh tông 1470, 500 năm gốm',
  'vi',
  'https://vi.wikipedia.org/wiki/L%C3%A0ng_g%E1%BB%91m_B%C3%A1t_Tr%C3%A0ng',
  true,
  now()
);

-- 1b. Bat Trang pottery village (en)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Bat Trang pottery village 500 years Gia Lam',
  'Tell me about Bát Tràng pottery village in Gia Lâm near Hà Nội: 500-year history from 1470 (Lê Thánh Tông), famous men ngọc (celadon) glaze, today a tourism site where visitors try pottery-making.',
  'Bát Tràng pottery village sits in Bát Tràng commune, Gia Lâm district, Hà Nội, on the southern bank of the Red River — facing the Old Quarter. Legend says pottery was brought here by Chinese artisans during the Lê Thánh Tông reign around 1470, making it more than 500 years old. Traditional specialities include men ngọc (jade-like celadon glaze in white and pale green), gốm hoa lam (blue-and-white) and antique-style pieces. The craft declined and revived over the centuries; after the 1986 economic reforms it opened to tourism as a craft village — today the village welcomes millions of visitors each year to watch the potters and try their hands at the wheel. A trip to Bát Tràng means walking between small workshops along the riverbank, learning to shape clay on a manual wheel, and buying teapots, statues and shrine wares to take home.',
  'bat trang, vietnamese pottery, gia lam hanoi, men ngoc celadon, hoa lam blue white, chinese artisans 1470, le thanh tong, pottery workshop tourist, 500 years craft',
  'en',
  'https://vi.wikipedia.org/wiki/L%C3%A0ng_g%E1%BB%91m_B%C3%A1t_Tr%C3%A0ng',
  true,
  now()
);

-- 2a. Làng lụa Vạn Phúc (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Làng lụa Vạn Phúc Hà Đông 1000 năm tuổi',
  'Kể về làng lụa Vạn Phúc ở phường Vạn Phúc, quận Hà Đông, Hà Nội: làng lụa cổ 1000 năm, sản phẩm lụa Phùng Xuân, lụa nhuộm chàm và những show-room Hà Nội mua sắm.',
  'Làng lụa Vạn Phúc (phường Vạn Phúc, quận Hà Đông) là một trong những làng lụa lâu đời nhất Việt Nam — theo truyền thuyết hơn 1000 năm tuổi, cùng với làng Nha Xá, Đông Thọ, Phùng. Sản phẩm truyền thống nổi tiếng: lụa Phùng Xuân (lụa đuôi nhện, dệt từ tơ tằm giã tay rất mảnh), lụa nhuộm chàm, áo dài lụa, khăn vuông, yếm. Năm 1958, Bộ phận quản lý du lịch Liên Xô đã liệt kê Vạn Phúc vào danh sách 49 làng nghề thủ công tiêu biểu. Trải qua chiến tranh và đô thị hoá, làng vẫn duy trì nghề — nay mở cửa đón du khách vào khu làng để xem các khung dệt tay, cửa hàng lụa bên đường, show-room trưng bày các bộ sưu tập áo dài.',
  'vạn phúc, lụa vạn phúc, làng nghề hà đông, lụa phùng xuân, đuôi nhện, lụa chàm, áo dài lụa, 1000 năm lụa, tơ tằm việt nam',
  'vi',
  'https://vi.wikipedia.org/wiki/L%E1%BB%A5a_V%E1%BA%A1n_Ph%C3%BAc',
  true,
  now()
);

-- 2b. Van Phuc silk (en)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Van Phuc silk village 1000 years Ha Dong Hanoi',
  'Tell me about Vạn Phúc silk village in Hà Đông district Hà Nội: 1000-year-old silk village famous for Phùng Xuân ''''đuôi nhện'''' (spider-silk type) weave, traditional indigo dyeing, and áo dài showrooms.',
  'Vạn Phúc silk village (Vạn Phúc ward, Hà Đông district) is one of Việt Nam''s oldest silk-craft villages — legend says more than 1000 years old, alongside neighbouring villages Nha Xá, Đông Thọ and Phùng. Traditional specialities include Phùng Xuân "đuôi nhện" silk — finely hand-woven silk so thin it looks like a spider''s thread — and indigo-dyed silk used for áo dài (the Vietnamese long dress), scarves and yếm (under-bodice). In 1958 the Soviet tourist office listed Vạn Phúc among 49 notable craft villages worldwide. Through wars and urbanisation the craft endured — today the village is open to visitors who watch hand-looms weaving silk, browse shops lining the road, and view showrooms of classic áo dài collections.',
  'van phuc silk, ha dong hanoi, phung xuan spider silk, indigo dye, ao dai vietnam, traditional hand loom, 1000 year old village, soviet tourist list 1958',
  'en',
  'https://vi.wikipedia.org/wiki/L%E1%BB%A5a_V%E1%BA%A1n_Ph%C3%BAc',
  true,
  now()
);

-- 3a. Làng đúc đồng Ngũ Xã (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Làng đúc đồng Ngũ Xã phố Hàng Bồ',
  'Kể về làng đúc đồng Ngũ Xã ở phố Hàng Bồ, quận Hoàn Kiếm Hà Nội: làng đúc đồng 900 năm, các sản phẩm đồ thờ, chuông, tượng đồng nổi tiếng.',
  'Làng đúc đồng Ngũ Xã (phường Hàng Bồ, quận Hoàn Kiếm, Hà Nội) là một trong những làng nghề đúc đồng lâu đời nhất Việt Nam — theo tài liệu hơn 900 năm tuổi. Nghề đúc đồng theo truyền thuyết khởi dựng từ thời Lý (1009-1225), khi các thợ đúc đồng hàng đầu được triệu về Thăng Long để đúc chuông đền, tượng Phật, lư hương. Sản phẩm truyền thống Ngũ Xã nổi tiếng: đồ đồng thờ cúng (lư hương, đỉnh đồng, tượng Phật), chuông đồng (mỗi quả nặng từ vài chục kg đến hàng tấn), và đồ trang trí (tượng đồng, đèn đồng, bình). Đến nay các xưởng đúc đồng vẫn hoạt động tại phố Hàng Bồ và chợ đồ cũ Đông Hồ — du khách có thể vào các cửa hàng để xem quy trình đúc thủ công và mua đồ đồng.',
  'ngũ xã, đúc đồng ngũ xã, hàng bồ hoàn kiếm, đồ thờ cúng, chuông đồng, đỉnh đồng, lư hương, làng nghề 900 năm, đúc đồng lý',
  'vi',
  'https://vi.wikipedia.org/wiki/Ng%C5%A9_X%C3%A3',
  true,
  now()
);

-- 3b. Ngu Xa bronze casting (en)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Ngu Xa bronze casting village 900 years Hanoi',
  'Tell me about Ngũ Xã bronze-casting village on Hàng Bồ street in Hoàn Kiếm, Hà Nội: 900-year-old foundry, traditional shrine bronzes (lư hương, đỉnh), bells (chuông), and Buddha statues.',
  'Ngũ Xã bronze village (Hàng Bồ ward, Hoàn Kiếm district, Hà Nội) is one of Việt Nam''s oldest bronze-casting villages — documents suggest more than 900 years of history. Legend says the craft was founded in the Lý dynasty (1009–1225), when master foundrymen were summoned to Thăng Long citadel to cast bells for temples, Buddha statues and incense burners. Ngũ Xã is renowned for shrine bronzes (lư hương, đỉnh đồng), temple bells (some weighing hundreds of kg, others a ton and a half), and decorative pieces (Buddha statues, lamps, vases). Today the bronze workshops still operate along Hàng Bồ street and at Đông Hồ antique market — visitors can step into workshops to watch the casting and buy bronze items.',
  'ngu xa, bronze casting hanoi, hang bo street, hoan kiem, shrine bronze, bronze bell, lu huong incense burner, dinh dong, 900 year craft village, ly dynasty foundry',
  'en',
  'https://vi.wikipedia.org/wiki/Ng%C5%A9_X%C3%A3',
  true,
  now()
);

-- 4a. Hoa đào Nhật Tân (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Hoa đào Nhật Tân Tết Nguyên Đán Hà Nội',
  'Kể về hoa đào Nhật Tân: làng hoa Tết nổi tiếng Hà Nội — đào phai, đào bích nở rộ cuối tháng Chạp, hàng trăm gốc đào cổ thụ đón năm mới.',
  'Làng hoa Nhật Tân (phường Nhật Tân, quận Tây Hồ, Hà Nội) là vựa hoa đào Tết lớn nhất miền Bắc, nằm bên bờ Hồ Tây. Người Nhật Tân trồng đào Tết hàng trăm năm — giống đào phai (màu hồng nhạt) và đào bích (màu hồng đậm) là phổ biến nhất. Hằng năm, từ giữa tháng Chạp âm lịch (tháng 12) các nhà vườn bắt đầu tuốt lá, ép đào nở đúng giao thừa và mùng 1 Tết. Hoa đào là biểu tượng Tết phương Bắc (phương Nam chuộng hoa mai). Khách thập phương đến Nhật Tân dạo chơi, chọn cành đào về trưng Tết — có cành cắt và cả gốc đào cổ thụ giá vài triệu đến vài chục triệu đồng. Tết Nguyên Đán Hà Nội không thể thiếu sắc đào.',
  'hoa đào nhật tân, làng hoa tây hồ, đào phai đào bích, tết nguyên đán, vựa đào hà nội, tuốt lá ép đào, hoa đào tết bắc bộ',
  'vi',
  'https://vi.wikipedia.org/wiki/Hoa_%C4%91%C3%A0o',
  true,
  now()
);

-- 4b. Nhat Tan peach blossom (en)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Nhat Tan peach blossom village Lunar Tet Hanoi',
  'Tell me about Nhật Tân peach blossom village (Tây Hồ Hà Nội): northern Vietnam''s biggest Tết peach blossom supplier — pale pink và deep-pink cultivars, farmers "ép" blooms by stripping leaves before lunar new year.',
  'Nhật Tân flower village (Nhật Tân ward, Tây Hồ district, Hà Nội) sits on the shore of West Lake and is the largest peach-blossom (hoa đào) supplier in Northern Việt Nam. Local growers have cultivated đào Tết for generations — the two famous cultivars are đào phai (pale pink) and đào bích (deep pink). Each year from mid-lunar December (tháng Chạp), the farmers strip the leaves from their trees to "ép" (force) blossoms to bloom precisely at lunar New Year''s Eve (giao thừa) and Tết''s first day. Hoa đào is the iconic Tết flower of the North (Southern Việt Nam prefers mai). Visitors from across Việt Nam come to Nhật Tân to wander among the trees and pick a branch or, for high prices, an entire potted old tree for the new year. A Hà Nội Tết is unimaginable without peachy colour.',
  'nhat tan peach blossom, west lake hanoi, dao phai pale pink, dao bich deep pink, tet flower north vietnam, stripped leaves technique, tet tradition hanoi flower market',
  'en',
  'https://vi.wikipedia.org/wiki/Hoa_%C4%91%C3%A0o',
  true,
  now()
);

-- 5a. Bún riêu cua Hà Nội (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Bún riêu cua Hà Nội ốc đá',
  'Kể về bún riêu cua: món bún cua đồng và cà chua kết hợp ở Hà Nội — "bún riêu cua ốc đá" nguyên liệu cua đồng xay, riêu vàng đậm, đậu rán, cà chua, ăn với rau sống.',
  'Bún riêu cua là món bún cua phổ biến ở miền Bắc Việt Nam, đặc biệt Hà Nội. Sợi bún nhỏ ăn kèm nước dùng nấu từ cua đồng xay (lọc lấy gạch và thịt cua, nước cua làm đông thành riêu cua), cà chua xay chín tạo màu đỏ vàng, đậu rán vàng, hành lá, mùi tàu, giấm/long não đánh màu đẹp. Quán Bún riêu cua ốc đá là tên chung của nhiều quán dân dã Hà Nội (chữ "ốc đá" lấy từ cuống hoa cà chua khi đun làm vị chua thanh). Món ăn kèm rau sống, ớt, và đĩa mắm tôm để chấm đậu rán. Mùa hè Hà Nội ăn bún riêu cùng chanh đá — ký ức vỉa hè.',
  'bún riêu cua, bún riêu cua ốc đá, cua đồng, riêu cua, đậu rán, cà chua, món mùa hè hà nội, quán vỉa hè, mắm tôm chấm đậu',
  'vi',
  'https://vi.wikipedia.org/wiki/B%C3%BAn_ri%C3%AAu',
  true,
  now()
);

-- 5b. Bun rieu Hanoi (en)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Bun rieu cua crab noodle soup Hanoi street',
  'Tell me about Bún riêu cua, the iconic Hà Nội rice-noodle soup: freshwater crab, tomato broth, fried tofu, fresh herbs, served with shrimp-paste dip on the side.',
  'Bún riêu cua is a popular Northern Vietnamese noodle soup — especially beloved in Hà Nội. Small rice vermicelli is served in a tangy broth made from freshwater cua đồng (field crab) that is pounded and strained; the crab roe and meat congeal into the iconic riêu (crab "curd") floating in golden-red tomato broth. The bowl is topped with golden fried tofu squares, scallion, dill (mùi tàu) and tomato wedges. Many sidewalk stalls brand themselves as "bún riêu cua ốc đá" — a name hinting at the slightly tart flavour from the tomato. Served with a basket of fresh herbs, sliced chili, lime and a small dish of mắm tôm shrimp paste to dip the tofu. A summer bowl of bún riêu with crushed ice is a classic Hà Nội ritual.',
  'bun rieu cua, freshwater crab soup, rice noodle hanoi, fried tofu, tomato broth, oc da flavor, mam tom shrimp paste dip, summer hanoi street food',
  'en',
  'https://en.wikipedia.org/wiki/Bun_rieu',
  true,
  now()
);

-- 6a. Chè Hà Nội (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Chè Hà Nội đỗ đỏ đỗ xanh',
  'Kể về chè Hà Nội: món tráng miệng ngọt phổ biến — chè đỗ đỏ, chè đỗ xanh, chè ngô, chè bưởi, chè khúc bạch — bán rong ở phố cổ và các quán chè nổi tiếng.',
  'Chè là danh từ chung cho nhóm món tráng miệng ngọt của Việt Nam, đặc biệt phong phú ở Hà Nội. Các loại phổ biến: chè đỗ đỏ (nước đỗ đỏ nấu đường, kết hợp bột lọc hoặc nếp); chè đỗ xanh (đỗ xanh đãi vỏ, nấu đường); chè ngô (ngô non nấu nước cốt dừa); chè bưởi (vỏ bưởi thái nhỏ ngâm nước, nấu chung với đậu); chè khúc bạch (lớp pudding trắng hình vuông nhân phô mai, ăn với nước cốt dừa và dâu tây). Chè Hà Nội được bán rong trên phố cổ vào mùa hè, và có các quán chè nổi tiếng như quán chè 4 Mùa, Bà Thi — vị giải nhiệt vỉa hè thường có thạch trắng, cốt dừa béo, đậu bùi.',
  'chè hà nội, chè đỗ đỏ, chè đỗ xanh, chè ngô, chè bưởi, chè khúc bạch, quán chè vỉa hè, tráng miệng hà nội, chè 4 mùa',
  'vi',
  'https://vi.wikipedia.org/wiki/Ch%C3%A8_(m%C3%B3n_%C4%83n)',
  true,
  now()
);

-- 6b. Che Hanoi sweet dessert soup (en)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Che Hanoi sweet dessert soups',
  'Tell me about Chè Hà Nội — Vietnamese sweet dessert soups: đậu đỏ (red bean), đậu xanh (mung bean), chè bắp (sweet corn), chè bưởi (pomelo), chè khúc bạch (pandan pudding) — street vendors and famous chè shops.',
  'Chè is the collective name for a family of sweet Vietnamese dessert drinks and soups, especially rich in Hà Nội. Common varieties include: chè đỗ đỏ (red-bean soup sweetened with sugar), chè đỗ xanh (peeled mung-bean soup), chè ngô / chè bắp (sweet corn in coconut cream), chè bưởi (candied pomelo-peel pearls with mung bean) and chè khúc bạch (white pandan-flavour pudding cubes served with coconut cream and fresh strawberry). Vendors push carts of chè through the Old Quarter in summer, and small chè shops (quán chè) like quán chè 4 Mùa, chè Bà Thi, are famous for their chilled glasses with jellies, coconut cream and sticky toppings — a beloved Hà Nội cooling ritual.',
  'che hanoi, che do do red bean, che do xanh mung bean, che ngo sweet corn, che buoi pomelo, che khuc bach pandan pudding, vietnam sweet soup, quan che old quarter',
  'en',
  'https://vi.wikipedia.org/wiki/Ch%C3%A8_(m%C3%B3n_%C4%83n)',
  true,
  now()
);

COMMIT;
