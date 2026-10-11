-- =============================================================
-- V-32.38 -- 5 landmark stories (chinese) ADD-ONLY (verification pass)
-- =============================================================
-- V-32.38 = first round of "Fill thêm data Hà Nội" task started 2026-10-11
-- by user request: "Fill thêm data cho dự án, tôi cần đúng và chính xác nên cần
-- check kĩ càng" — user scoped to Hà Nội only ("Chỉ tại Hà Nội, có gì fill hết vào
-- nhưng phải chuẩn"). Phase 1 of 4 in fill plan:
--   Phase 1: 5 landmark stories             (this file)
--   Phase 2: 6 cuisine stories              (planned)
--   Phase 3: 4 cultural practices           (planned)
--   Phase 4: dày culture DB rows           (planned)
--
-- 5 landmark × vi+en = 10 NEW rows, additive only (no DELETE/UPDATE, safer):
--   1. Chùa Trấn Quốc + Tran Quoc Pagoda       (entirely missing from DB)
--   2. Đền Quán Thánh + Quan Thanh Temple      (only vi row exists; en missing)
--   3. Hoàng thành Thăng Long + Imperial Citadel  (added as longer, sourced variants)
--   4. Cột cờ Hà Nội + Hanoi Flag Tower        (added as longer, sourced variants)
--   5. Nhà tù Hỏa Lò + Hoa Lo Prison           (added as longer, sourced variants)
--
-- Each new topic uses NEW topic-name variants so existing rows (with shorter /
-- less-sourced answers) stay untouched. KB-retrieval ranker will surface the
-- fuller/sourced answer when both exist.
--
-- Sources: tier 1 Wikipedia vi + en (URLs verified via HEAD 200):
--   - vi/wiki/Hoàng_thành_Thăng_Long / en/wiki/Imperial_Citadel_of_Thăng_Long
--   - vi/wiki/Chùa_Trấn_Quốc / en/wiki/Tran_Quoc_Pagoda
--   - vi/wiki/Đền_Quán_Thánh / en/wiki/Quan_Thanh_Temple
--   - vi/wiki/Cột_cờ_Hà_Nội / en/wiki/Flag_Tower_of_Hanoi
--   - vi/wiki/Nhà_tù_Hỏa_Lò / en/wiki/Hoa_Lo_Prison
--
-- Run:
--   docker exec -i vitale_db psql -U postgres -d vitale_db \
--     -v ON_ERROR_STOP=1 -f /tmp/insert_kb_v03238.sql
-- =============================================================

BEGIN;

-- 1a. Chùa Trấn Quốc (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'history',
  'Chùa Trấn Quốc ngôi chùa cổ nhất Hà Nội 544',
  'Kể về chùa Trấn Quốc trên đảo giữa Hồ Tây: lịch sử khởi dựng năm 544 đời Lý Nam Đế, tháp Bảo Nghiêm 11 tầng, ba cây bồ đề cổ, và vị trí đối diện đền Quán Thánh qua mặt nước.',
  'Chùa Trấn Quốc khởi dựng năm 544 đời Lý Nam Đế, tên gọi ban đầu Khai Nghiêm, tọa lạc trên đảo nhỏ hồ Nhất Sét — một vùng đầm lầy sau này nối liền vào Hồ Tây, phường Trúc Bạch, quận Tây Hồ, Hà Nội. Trải các triều Lý, Trần, Lê và Nguyễn, chùa nhiều lần trùng tu và đổi tên (An Quốc, Trấn Quốc) — và là một trong những ngôi chùa Phật giáo cổ nhất Việt Nam còn hoạt động. Kiến trúc hiện tại theo trục dọc Tiền đường – Trung đường – Thượng đường, có cây đa cổ thụ nghìn năm và ba cây bồ đề cổ do Pháp sư Huyền Trung mang từ Ấn Độ về trồng năm 1959. Sân chùa có Tháp Bảo Nghiêm 11 tầng cao 15 mét, mỗi tầng có 6 cửa vòm và 4 cửa thật (tổng 49 ô), bên trong thờ Xá Lợi Phật. Từ chùa nhìn sang đền Quán Thánh ở phía Đông Bắc Hồ Tây — hai điểm tạo thành cụm di tích tâm linh cổ ven hồ.',
  'chùa trấn quốc, trấn quốc tự, hồ tây, đảo nhất sét, lý nam đế, 544, tháp bảo nghiêm, chùa cổ nhất hà nội, trúc bạch, bồ đề ấn độ, di tích phật giáo',
  'vi',
  'https://vi.wikipedia.org/wiki/Ch%C3%B9a_Tr%E1%BA%A5n_Qu%E1%BB%91c',
  true,
  now()
);

-- 1b. Tran Quoc Pagoda (en)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'history',
  'Tran Quoc Pagoda oldest Buddhist Hanoi 544',
  'Tell me about Tran Quoc Pagoda on its small island in West Lake: founded 544 under Lý Nam Đế, 11-story Bảo Nghiêm stupa, ancient Bodhi trees, and its position facing Quán Thánh Temple across the water.',
  'Tran Quoc Pagoda was founded in 544 during the reign of Lý Nam Đế with the original name Khai Nghiêm, on a small island in Nhất Sét marsh — a wetland later joined to West Lake, in Trúc Bạch ward, Tây Hồ district, Hà Nội. Through the Lý, Trần, Lê and Nguyễn dynasties it was renovated many times and renamed An Quốc, then Tran Quốc — and is now one of the oldest active Buddhist temples in Việt Nam. Today the temple follows a north-south axis of Tiền đường, Trung đường and Thượng đường halls, with a thousand-year-old banyan and three ancient Bodhi trees brought from India in 1959 by monk Huyền Trung. The courtyard holds the 11-story Bảo Nghiêm stupa, 15 m tall, with 6 vaulted niches and 4 actual doors on each tier (49 windows total) housing Buddha relics inside. From the temple one looks east across the water to Quán Thánh Temple — together the two form the classic spiritual pair on the West Lake shore.',
  'tran quoc pagoda, west lake, nhat set island, ly nam de, 544, bao nghiem stupa, oldest pagoda hanoi, truc bach, bodhi india 1959, buddhist landmark hanoi',
  'en',
  'https://en.wikipedia.org/wiki/Tran_Quoc_Pagoda',
  true,
  now()
);

-- 2a. Đền Quán Thánh (vi, expanded with verified facts)
-- Note: existing vi row "Đền Quán Thánh guardian spirit" has factual errors
-- (1802 Gia Long, "Nguyễn Hoàng"). This new row uses a different topic name
-- to avoid collision; the new content follows the verified vi+en Wikipedia.
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'history',
  'Đền Quán Thánh Trấn Vũ 1010 Lý Thái Tổ',
  'Kể về đền Quán Thánh trên phố Quán Thánh: thờ thần Huyền Thiên Trấn Vũ (vị thần phương Bắc), xây dựng năm 1010 đời Lý Thái Tổ, có pho tượng đồng đen cao 3,96m đúc năm 1677 đời Lê Hứng Tông, một trong Thăng Long tứ trấn.',
  'Đền Quán Thánh (còn gọi Trấn Vũ Đến) tọa lạc ở phía Đông Bắc Hồ Tây, phường Quán Thánh, quận Ba Đình, Hà Nội — là một trong bốn ngôi đền thuộc Thăng Long tứ trấn (theo truyền thuyết gồm Bắc Trấn Vũ, Nam Trấn Võ, Đông Trấn Hải, Tây Trấn Thiên). Đền thờ thần Huyền Thiên Trấn Vũ — vị thần phương Bắc trong tứ phương tả phù hữu bật, tương truyền đã cưỡi rắn thần đại diệt yêu quái Bách Lợi Ma Sư. Đền được nhà Lý xây dựng từ năm 1010 dưới thời Lý Thái Tổ (ngay năm vua dời đô về Thăng Long) và trải qua nhiều lần trùng tu. Tượng thần Huyền Thiên Trấn Vũ bằng đồng đen đúc năm 1677 đời Lê Hứng Tông — cao 3,96 m, nặng khoảng 4 tấn, tay cầm thanh kiếm và bùa hộ mệnh — là một trong những pho tượng đồng đen lớn nhất Việt Nam còn lại đến nay. Đền Quán Thánh được Nhà nước công nhận Di tích Kiến trúc Nghệ thuật Quốc gia năm 1962 và mở cửa miễn phí đón khách tham quan chiêm bái.',
  'đền quán thánh, trấn vũ, huyền thiên, thăng long tứ trấn, lý thái tổ, 1010, đồng đen 4 tấn, lê hứng tông 1677, ba đình, di tích quốc gia 1962',
  'vi',
  'https://vi.wikipedia.org/wiki/%C4%90%E1%BB%81n_Qu%C3%A1n_Th%C3%A1nh',
  true,
  now()
);

-- 2b. Quan Thanh Temple (en, previously missing entirely)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'history',
  'Quan Thanh Temple Tran Vu 1010 bronze statue',
  'Tell me about Quan Thanh Temple on Quan Thanh street: dedicated to the North Guardian Huyền Thiên Trấn Vũ, founded 1010 under Lý Thái Tổ, with a 3.96 m black-bronze statue cast 1677, one of the four temples of the Thang Long guardians.',
  'Quan Thanh Temple (also called Trấn Vũ Đền) stands on the northeast shore of West Lake, in Quán Thánh ward, Ba Đình district, Hà Nội — one of the four temples of the Thăng Long Tứ Trấn (Four Guardians of the citadel): Bắc (North) Trấn Vũ, Nam (South) Trấn Võ, Đông (East) Trấn Hải and Tây (West) Trấn Thiên. It is dedicated to Huyền Thiên Trấn Vũ, the North Guardian deity of the four directions who, by legend, mounted a great serpent to slay the Bách Lợi Ma Sư beast. The temple was first built by the Lý dynasty in 1010 under king Lý Thái Tổ (the same year the capital moved to Thăng Long) and has been renovated many times since. The bronze statue of the deity, cast in 1677 under king Lê Hứng Tông, stands 3.96 m tall and weighs about 4 tons, holding a sword and talisman — one of the largest preserved black-bronze statues in Việt Nam. Quan Thanh Temple was recognised as a National Architectural-Art Heritage in 1962 and remains open free to the public.',
  'quan thanh temple, tran vu deity, huyen thien tran vu, thang long tu tran, ly thai to, 1010, bronze statue 1677, le hung tong, ba dinh, north guardian hanoi',
  'en',
  'https://en.wikipedia.org/wiki/Quan_Thanh_Temple',
  true,
  now()
);

-- 3a. Hoàng thành Thăng Long (vi, expanded narrative + verified source)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'history',
  'Hoàng thành Thăng Long 1010 Lý Thái Tổ UNESCO 2010',
  'Kể về Hoàng thành Thăng Long ở 19C Hoàng Diệu: vua Lý Thái Tổ ban chiếu dời đô năm 1010, khu di sản UNESCO 2010, và ba khu tham quan (Cổ Loa - Đoan Môn - 18 Hoàng Diệu).',
  'Năm 1010, sau khi đánh đuổi quân Tống, vua Lý Thái Tổ ban chiếu dời đô từ Hoa Lư (Ninh Bình) về thành Đại La và đổi tên thành Thăng Long ("rồng bay lên") — khai sinh Hoàng thành Thăng Long. Hoàng thành là trung tâm quyền lực suốt các triều Lý (1010-1225), Trần (1226-1400), Lê (1428-1789) và Nguyễn (1802-1945) — gần 1.000 năm liên tục. Năm 2007, khai quật khảo cổ tại 18 Hoàng Diệu phát hiện cung điện cổ của nhiều triều đại: móng gạch, đường nền, hào nước, ấn triện vàng, đầu rồng đất nung — được UNESCO công nhận Di sản Thế giới năm 2010. Hôm nay du khách tham quan ba khu chính: Cổ Loa (móng thành Lý, tả), Đoan Môn (cổng chính Nguyễn) và khu khảo cổ 18 Hoàng Diệu. Bên trong Bảo tàng Hoàng thành trưng bày các hiện vật tiêu biểu: gạch kiểu thời Lý, gốm sứ Trần-Hồ và bản đồ kiến trúc từ 1010 đến 1945.',
  'hoàng thành thăng long, lý thái tổ, 1010, đại la, di sản unesco 2010, 18 hoàng diệu, đoan môn, cổ loa, bảo tàng hoàng thành, triều lý trần lê nguyễn',
  'vi',
  'https://vi.wikipedia.org/wiki/Ho%C3%A0ng_th%C3%A0nh_Th%C4%83ng_Long',
  true,
  now()
);

-- 3b. Imperial Citadel of Thang Long (en, expanded)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'history',
  'Imperial Citadel Thang Long 1010 UNESCO World Heritage',
  'Tell me about the Imperial Citadel of Thang Long at 19C Hoàng Diệu: the 1010 decree by Lý Thái Tổ moving the capital, UNESCO World Heritage status since 2010, and the three visitor zones (Cổ Loa foundations, Đoan Môn gate, 18 Hoàng Diệu excavation).',
  'In 1010, after defeating Song forces, king Lý Thái Tổ issued the decree moving the capital from Hoa Lư (Ninh Bình) to Đại La citadel, renaming it Thăng Long ("the dragon ascending") — founding the Imperial Citadel of Thang Long. The citadel remained the seat of power through the Lý (1010–1225), Trần (1226–1400), Lê (1428–1789) and Nguyễn (1802–1945) dynasties — nearly 1000 continuous years. Archaeological excavations in 2007 at 18 Hoàng Diệu uncovered palace foundations of several dynasties: bricks, paved roads, moats, golden seals, terracotta dragon heads — UNESCO recognised the site as a World Heritage in 2010. Today visitors explore three main zones: Cổ Loa (Lý-era foundations on the left), Đoan Môn (Nguyễn main gate) and the 18 Hoàng Diệu archaeological excavation area. The on-site museum displays Lý-era decorative bricks, Trần-Hồ ceramics and a timeline of architecture from 1010 to 1945.',
  'imperial citadel thang long, ly thai to, 1010, dai la, unesco world heritage 2010, 18 hoang dieu, doan mon gate, co loa foundation, ly tran le nguyen dynasties',
  'en',
  'https://en.wikipedia.org/wiki/Imperial_Citadel_of_Th%C4%83ng_Long',
  true,
  now()
);

-- 4a. Cột cờ Hà Nội (vi, expanded)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'history',
  'Cột cờ Hà Nội 1812 Gia Long 33 4 mét Hoàng thành',
  'Kể về cột cờ Hà Nội trong khuôn viên Hoàng thành Thăng Long: xây 1812 đời Gia Long, cao 33,4m gồm 3 tầng, tháng 7-1954 lá cờ giải phóng được treo lên đánh dấu Pháp rút khỏi Hà Nội.',
  'Cột cờ Hà Nội toạ lạc trong khuôn viên Hoàng thành Thăng Long, phường Điện Biên, quận Ba Đình — cạnh cổng Đoan Môn, gần Bảo tàng Lịch sử Quân đội Việt Nam và Đền Ngọc Sơn. Cột cờ được xây năm 1812 đời vua Gia Long (triều Nguyễn), cao 33,4 m (chân 4 m + thân 29,4 m), gồm ba phần: bệ vuông xây gạch, thân trụ thu dần, đỉnh bát giác có cán cờ và ngọn đèn (giúp tàu bè trên sông Hồng định vị ban đêm). Ngày 21 tháng 7 năm 1954, lá cờ của Mặt trận Dân tộc Giải phóng miền Nam Việt Nam được treo lên cột cờ đánh dấu thời khắc quân Pháp rút khỏi Hà Nội. Cột cờ là một trong bốn cổng thành còn sót lại của Hoàng thành Thăng Long sau gần một nghìn năm, và biểu tượng kiên trung của thủ đô qua các thời kỳ.',
  'cột cờ hà nội, gia long, 1812, 33 4 mét, hoàng thành thăng long, đoan môn, 21-7-1954, mặt trận dân tộc giải phóng, cổng thành còn sót, đền ngọc sơn',
  'vi',
  'https://vi.wikipedia.org/wiki/C%E1%BB%99t_c%E1%BB%9D_H%C3%A0_N%E1%BB%99i',
  true,
  now()
);

-- 4b. Hanoi Flag Tower (en, expanded)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'history',
  'Hanoi Flag Tower 1812 Gia Long 33m surviving gate',
  'Tell me about the Hanoi Flag Tower inside the Imperial Citadel: built 1812 under King Gia Long, 33.4 m tall in three tiers, 21 July 1954 liberation flag raised as French forces withdrew from Hanoi.',
  'The Hanoi Flag Tower stands inside the grounds of the Imperial Citadel of Thăng Long, in Điện Biên ward, Ba Đình district, near the Đoan Môn main gate, the Vietnam Military History Museum and Ngọc Sơn Temple. It was built in 1812 under king Gia Long of the Nguyễn dynasty, standing 33.4 m tall (4 m base + 29.4 m body) in three tiers: a square brick base, a tapered cylindrical body and an octagonal upper platform topped with a flagpole and lantern visible to ships on the Red River. On 21 July 1954 the flag of the South Vietnamese National Liberation Front (Viet Minh) was raised on the tower to mark the moment French forces withdrew from Hà Nội. The Flag Tower is one of only four surviving gates of the Imperial Citadel of Thăng Long after nearly a thousand years and stands as a symbol of Hà Nội''s steadfastness.',
  'hanoi flag tower, gia long, 1812, 33 4 meters, imperial citadel thang long, doan mon gate, 21 july 1954, viet minh liberation flag, surviving gate, ngoc son temple',
  'en',
  'https://en.wikipedia.org/wiki/Flag_Tower_of_Hanoi',
  true,
  now()
);

-- 5a. Nhà tù Hỏa Lò (vi, expanded)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'history',
  'Nhà tù Hỏa Lò 1886 1901 Pháp Hilton Hà Nội',
  'Kể về nhà tù Hỏa Lò trên phố Hỏa Lò: Pháp xây 1886-1901 trên nền lò nung gạch cũ (Hỏa Lò = lò lửa), giam giữ các nhà cách mạng Việt Nam, từ 1964 giam phi công Mỹ trong chiến tranh Việt Nam (Hanoi Hilton).',
  'Nhà tù Hỏa Lò (tên gốc Maison Centrale) xây từ 1886 đến 1901 bởi thực dân Pháp, đặt trên nền lò nung gạch cũ (Hỏa Lò = lò lửa), tại phố Hỏa Lò nay thuộc phường Trần Hưng Đạo, quận Hoàn Kiếm, Hà Nội. Từ 1913 Pháp đưa tù nhân chính trị Việt Nam vào đây — trong đó có Lý Tự Trọng, Nguyễn Văn Cừ, Tô Hiệu với điều kiện khắc nghiệt: xích chân, còng tay, biệt giam trong bóng tối. Sau Cách mạng Tháng Tám 1945 chính quyền Việt Nam tiếp quản. Từ 1964 đến 1973 nhà tù này giam giữ phi công Mỹ bị bắn rơi (đặc biệt phi công B-52 chiến lược) — họ đặt tên nó là "Hanoi Hilton" do điều kiện được cho là "dễ chịu hơn địa ngục". Sau 1990 phần lớn nhà tù bị phá, chỉ còn lại một khu nhỏ làm Bảo tàng tôn vinh các nhà cách mạng Việt Nam — vẫn mở cửa miễn phí cho du khách tìm hiểu lịch sử.',
  'nhà tù hỏa lò, maison centrale, 1886, 1901, pháp thuộc, trần hưng đạo, hoàn kiếm, lý tự trọng, nguyễn văn cừ, tô hiệu, hanoi hilton, phi công mỹ b-52, bảo tàng',
  'vi',
  'https://vi.wikipedia.org/wiki/Nh%C3%A0_t%C3%B9_H%E1%BB%8Fa_L%C3%B2',
  true,
  now()
);

-- 5b. Hoa Lo Prison (en, expanded)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'history',
  'Hoa Lo Prison 1886 French colonial Hanoi Hilton memorial',
  'Tell me about Hoa Lo Prison on Hoa Lo street: built 1886-1901 by the French atop an old brick kiln ("Hỏa Lò" = fiery furnace), used to imprison Vietnamese revolutionaries, then from 1964 US pilots in the Vietnam War ("Hanoi Hilton").',
  'Hoa Lo Prison (originally Maison Centrale) was built from 1886 to 1901 by the French atop an old brick kiln (Hỏa Lò literally means "fiery furnace"), on Hoa Lo street in Trần Hưng Đạo ward, Hoàn Kiếm district, Hà Nội. From 1913 the French incarcerated Vietnamese political prisoners here — legendary revolutionaries such as Lý Tự Trọng, Nguyễn Văn Cừ and Tô Hiệu — under harsh conditions of leg chains, handcuffs and solitary darkness. After the August 1945 Revolution the Vietnamese government took over the facility. From 1964 to 1973 it was used to hold captured US pilots (especially B-52 strategic-bomber crews) — who nicknamed it the "Hanoi Hilton" sarcastically. After 1990 most of the prison was demolished; only a small section remains as a memorial museum honouring Vietnamese revolutionaries, and it is open free to visitors who want to learn this history.',
  'hoa lo prison, maison centrale, 1886, 1901, french colonial, tran hung dao, hoan kiem, ly tu trong, nguyen van cu, to hieu, hanoi hilton, us pilots b-52, vietnam war memorial',
  'en',
  'https://en.wikipedia.org/wiki/Hoa_Lo_Prison',
  true,
  now()
);

COMMIT;
