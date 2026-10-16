-- =============================================================
-- V-32.18 (V-018) -- KB entries: 3 quán ăn iconic Hà Nội
-- =============================================================
-- User feedback V-018 (FINDINGS.md): chatbot thiếu KB rows về Phở Hà Nội
-- và quán ăn -- dẫn đến hallucination khi user hỏi "best phở", "best bún chả",
-- "best cà phê trứng" (V-32.13b test response tự recommend 3 quán không có
-- trong KB -- vi phạm rule 1 "LUÔN DÙNG KB LÀM GROUND TRUTH").
--
-- Quyết định user (chat 12:14):
--   - Research kĩ từng quán trước khi viết (Wikipedia vi/en làm primary,
--     cite URL-encoded, KHÔNG fabrication).
--   - 3 quán có Wikipedia đầy đủ: Chả Cá Lã Vọng, Bún Chả Hương Liên,
--     Cà phê Giảng. Skip Phở Thìn round này (không có Wikipedia entry riêng).
--   - Category: 'food' (gộp restaurant + cafe) -- tránh phân mảnh schema.
--   - 6 rows = 3 quán x 2 ngôn ngữ, ~150-165 từ/answer theo V-32.10 pattern.
--
-- Run:
--   docker exec -i vitale_db psql -U postgres -d vitale_db \
--     < scripts/insert_kb_v018.sql

BEGIN;

-- ─────────────────────────────────────────────────────────────────────────
-- 1. DELETE existing rows for the 3 target topics to avoid duplicates.
--    Idempotent -- no-op nếu chưa có.
-- ─────────────────────────────────────────────────────────────────────────
DELETE FROM hanoi_knowledge
WHERE category = 'food'
  AND topic IN (
    'Chả cá Lã Vọng 14 Chả Cá turmeric grilled fish',
    'Bún chả Hương Liên Obama 24 Lê Văn Hưu',
    'Cà phê Giảng Nguyễn Hữu Huân egg coffee 1946'
  );

-- ─────────────────────────────────────────────────────────────────────────
-- 2. INSERT 6 rows (3 topics x 2 langs, ~150-165 từ each).
-- ─────────────────────────────────────────────────────────────────────────

-- VI: Chả cá Lã Vọng -- Nhà hàng 1871, phố Chả Cá Hoàn Kiếm
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Chả cá Lã Vọng 14 Chả Cá turmeric grilled fish',
    'Kể về Chả cá Lã Vọng -- nhà hàng cá nướng nghệ ở phố Chả Cá, lịch sử gia đình Đoàn từ 1871, cách ăn truyền thống với bún và mắm tôm.',
    'Chả cá Lã Vọng là tên nhà hàng và món ăn đặc sản Hà Nội, gắn liền với gia đình họ Đoàn ở số 14 phố Chả Cá (tên cũ Hàng Sơn), quận Hoàn Kiếm, từ năm 1871. Món ăn làm từ phi-lê cá lăng tươi ướp nước cốt riềng, nghệ, mẻ, hạt tiêu và mắm tôm, kẹp vỉ nướng trên than củi, khi ăn mới trút vào chảo mỡ sôi ngay tại bàn cùng hành hoa và thìa là. Thực khách dùng kèm bún tươi, bánh đa nướng, lạc rang, dọc hành chẻ ngâm giấm và chén mắm tôm pha chanh-ớt-rượu. Tên Lã Vọng gắn với tượng Khương Tử Nha câu cá trong nhà -- biểu tượng người tài đợi thời. Năm 2006 nhà hàng được công nhận Di sản Ẩm thực Việt Nam; cả phố Hàng Sơn cũng được đổi tên thành phố Chả Cá. Giá khoảng 350.000 VND/người (2026), phục vụ trưa 11:30-13:30 và tối 17:30-21:00. Món ăn phải ăn nóng, dùng đũa gắp từ chảo vào bát con rồi rưới nước mỡ sôi trước khi trộn bún.',
    'vi',
    'cha ca la vong, cha ca, ca lang, nghe, rieng, bun cha ca, pho cha ca, doan family, 1871, hoan kiem, hang son, di san am thuc',
    'https://vi.wikipedia.org/wiki/Ch%E1%BA%A3_c%C3%A1_L%C3%A3_V%E1%BB%8Dng',
    true,
    NOW()
);

-- EN: Chả Cá Lã Vọng
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Chả cá Lã Vọng 14 Chả Cá turmeric grilled fish',
    'Tell me about Chả Cá Lã Vọng -- the 1871 turmeric-grilled fish restaurant on Chả Cá Street, the Đoàn family legacy, and the traditional way to eat the dish.',
    'Chả Cá Lã Vọng is both a signature Hanoi dish and a 150-year-old restaurant at 14 Chả Cá Street (formerly Hàng Sơn) in Hoàn Kiếm, run by the Đoàn family since 1871. Hemibagrus (cá lăng) fillets are marinated in galangal, turmeric, fermented rice (mẻ), pepper and shrimp paste, charcoal-grilled on skewers, then tossed tableside in a hot pan of sizzling fat with dill and spring onions. Diners eat the fish with rice vermicelli, grilled rice crackers, roasted peanuts, pickled shallots and a pungent shrimp-paste dipping sauce (mắm tôm) spiked with lime and chili. The restaurant name (Lã Vọng) references a statue of Khương Tử Nha fishing, a literary symbol of a hidden talent awaiting his hour. In 2006 the original restaurant was recognised as a Vietnam Culinary Heritage site; the entire street was renamed Phố Chả Cá (Grilled Fish Lane) in the dish honour. A set meal costs about 350,000 VND (US$14) per person as of 2026; service runs lunch 11:30-13:30 and dinner 17:30-21:00. Eat it hot: the fish is fully cooked on the grill, so use chopsticks only to plate.',
    'en',
    'cha ca la vong, cha ca, hemibagrus, catfish, turmeric, galangal, doan family, 1871, hoan kiem, cha ca street, culinary heritage, michelin',
    'https://en.wikipedia.org/wiki/Cha_Ca_La_Vong',
    true,
    NOW()
);

-- VI: Bún chả Hương Liên -- "Bún chả Obama", 24 Lê Văn Hưu
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Bún chả Hương Liên Obama 24 Lê Văn Hưu',
    'Kể về quán Bún chả Hương Liên ở 24 Lê Văn Hưu -- nơi Obama ăn cùng Bourdain năm 2016, công thức gia truyền, combo Obama và danh sách Michelin.',
    'Bún chả Hương Liên (còn gọi là Bún chả Obama) là quán ăn gia đình ở số 24 phố Lê Văn Hưu, phường Phan Chu Trinh, quận Hai Bà Trưng, Hà Nội -- nổi tiếng toàn cầu từ bữa tối ngày 23/5/2016 của cựu Tổng thống Mỹ Barack Obama cùng đầu bếp Anthony Bourdain trong chương trình Parts Unknown. Quán mở từ những năm 1990, do bà Nguyễn Thị Liên làm chủ, vẫn nướng chả trên than củi theo công thức gia truyền 30 năm. Thực đơn gồm bún chả (bún tươi + chả thịt ba chỉ nướng + chả viên), nước chấm chua-ngọt pha từ mắm, đu đủ xanh và cà rốt muối; ăn kèm nem cua bể và nem hải sản. Combo Obama gồm một suất bún chả + một nem vuông + một lon bia Hà Nội giá 130.000 VND -- đúng nguyên mẫu bữa ăn của Tổng thống. Năm 2023 quán lọt vào Top 70 Hà Nội được Michelin Selected. Mở cửa 8:00-20:00, giá 40.000-70.000 VND/suất; nên đến trước 11:00 để tránh đông. Cơ sở 2: 14 ngõ 59 Láng Hạ, Đống Đa.',
    'vi',
    'bun cha huong lien, bun cha obama, obama, anthony bourdain, le van huu, nguyen thi lien, hai ba trung, michelin selected, combo obama, 2016, parts unknown',
    'https://en.wikipedia.org/wiki/Bun_cha',
    true,
    NOW()
);

-- EN: Bún Chả Hương Liên
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Bún chả Hương Liên Obama 24 Lê Văn Hưu',
    'Tell me about Bún chả Hương Liên -- the Obama-Bourdain restaurant at 24 Lê Văn Hưu, the family recipe, the Obama combo and its Michelin status.',
    'Bún chả Hương Liên -- nicknamed Bún chả Obama since 2016 -- is a family-run eatery at 24 Lê Văn Hưu Street in Hai Bà Trưng District, famous worldwide as the site of U.S. President Barack Obama dinner with chef Anthony Bourdain on 23 May 2016, filmed for CNN Parts Unknown. Mrs Nguyễn Thị Liên has run the shop since the 1990s, charcoal-grilling fatty pork belly and pork patties over the same 30-year recipe. The meal arrives as a plate of cold rice vermicelli, a bowl of warm grilled pork, a small dish of pickled papaya and carrot, and a dipping broth of fish sauce, sugar, lime, garlic and chili -- mixed at the table. The signature Combo Obama (bún chả + a fried spring roll + a Hanoi beer) recreates the President exact order for 130,000 VND. In 2023 the restaurant was named to Michelin Selected list of Hà Nội top 70 eateries. Open daily 8:00-20:00; main dishes run 40,000-70,000 VND. Arrive before 11:00 to skip the queue. A second branch operates at 14 ngõ 59 Láng Hạ, Đống Đa.',
    'en',
    'bun cha huong lien, bun cha obama, obama, bourdain, parts unknown, le van huu, hai ba trung, michelin selected, 2016, phan chu trinh',
    'https://en.wikipedia.org/wiki/Bun_cha',
    true,
    NOW()
);

-- VI: Cà phê Giảng -- Cà phê trứng 1946, 39 Nguyễn Hữu Huân
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Cà phê Giảng Nguyễn Hữu Huân egg coffee 1946',
    'Kể về Cà phê Giảng -- quán cà phê trứng nổi tiếng nhất Hà Nội, công thức 1946 của ông Nguyễn Văn Giảng từ khách sạn Metropole, và 2 cơ sở hiện nay.',
    'Cà phê Giảng là tiệm cà phê trứng nổi tiếng nhất Hà Nội, do ông Nguyễn Văn Giảng -- cựu pha chế viên khách sạn 5 sao Sofitel Legend Metropole -- sáng lập năm 1946 tại phố Cầu Gỗ. Công thức ra đời trong bối cảnh khan hiếm sữa tươi thời hậu chiến: lòng đỏ trứng gà đánh bông với sữa đặc và đường, đánh nóng trên bếp cách thủy rồi đổ lên cốc cà phê phin -- tạo lớp kem vàng sánh mịn trên mặt. Thực khách dùng thìa nhỏ ăn lớp kem trước rồi uống cà phê bên dưới; cốc được đặt trong chén nước ấm để giữ nhiệt. Trụ sở chính hiện nay tại số 39 Nguyễn Hữu Huân, Hoàn Kiếm (do con trai út Nguyễn Trí Hòa mở từ 2007, địa chỉ du khách quốc tế hay tìm đến nhất); cơ sở thứ hai tại 106 Yên Phụ (do con thứ Nguyễn Trí Đức mở từ 2006, yên tĩnh hơn, người bản địa hay lui tới). Giá 25.000-40.000 VND/cốc, menu còn có cacao trứng, matcha trứng và phiên bản đá; mở cửa từ sáng sớm đến tối mỗi ngày.',
    'vi',
    'ca phe giang, egg coffee, ca phe trung, nguyen van giang, 1946, nguyen huu huan, hoan kiem, yen phu, metropole, soft boiled egg coffee',
    'https://vi.wikipedia.org/wiki/C%C3%A0_ph%C3%AA_Gi%E1%BA%A3ng',
    true,
    NOW()
);

-- EN: Giang Café -- Egg coffee
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'food',
    'Cà phê Giảng Nguyễn Hữu Huân egg coffee 1946',
    'Tell me about Giang Café (Cà phê Giảng) -- the 1946 egg-coffee institution founded by a former Metropole bartender, and its two current branches in Hà Nội.',
    'Giang Café (Cà phê Giảng), founded in 1946 by Mr Nguyễn Văn Giảng -- a former bartender at the Sofitel Legend Metropole hotel -- is Hà Nội most iconic egg-coffee address and the birthplace of cà phê trứng. The recipe was born of post-war milk scarcity: egg yolks whisked with condensed milk and sugar, gently heated over a bain-marie until airy, then poured over robusta coffee brewed in a traditional phin filter. The drink arrives as two layers -- a thick pale-gold foam over a dark bitter base -- and is eaten with a small spoon before sipping. The cup is set in a bowl of warm water to retain heat. Two branches operate today: the famous 39 Nguyễn Hữu Huân in Hoàn Kiếm (opened 2007 by youngest son Nguyễn Trí Hòa, frequented by international tourists) and the quieter 106 Yên Phụ (opened 2006 by second son Nguyễn Trí Đức, beloved by locals). A cup of egg coffee runs 25,000-40,000 VND; the menu also includes egg-cocoa, egg-matcha and iced versions. Open daily from early morning until late evening.',
    'en',
    'giang cafe, egg coffee, ca phe trung, nguyen van giang, 1946, metropole, nguyen huu huan, yen phu, hoan kiem, robusta, phin filter, bain marie',
    'https://en.wikipedia.org/wiki/Egg_coffee',
    true,
    NOW()
);

COMMIT;

-- Verify count
SELECT category, language, count(*)
FROM hanoi_knowledge
WHERE category = 'food'
GROUP BY category, language
ORDER BY language;
