-- =============================================================
-- V-32.10 (V-017) — KB entries thiếu cặp ngôn ngữ (vi/en)
-- =============================================================
-- User feedback V-017 (FINDINGS.md:169): 3 entry KB thiếu cặp ngôn ngữ.
-- Quyết định user (ask_user batch 22:13):
--   - Bỏ entry #2 'Đình Bảo Hà' (không tìm thấy Wikipedia vi/en cho đình
--     cùng tên; 'Đền Bảo Hà' ở Lào Cai ngoài phạm vi Hà Nội).
--   - Entry #1 '48 Hàng Ngang': vi Wikipedia + VNP English làm source EN.
--   - Entry #3 'Đền Quán Thánh': vi+en Wikipedia đều có full article.
-- Result: 4 rows total (2 entries × 2 langs).
--
-- Reference: key-facts.json + topics.json giữ nguyên topic string để
-- re-seed bằng GenerateHanoiKb tool vẫn match (tool dùng topic làm key).
--
-- WHAT THIS SCRIPT DOES
--   1. DELETE existing rows (idempotent — no-op nếu chưa có) cho 2 topic
--      này để tránh duplicate row khi partial previous seed.
--   2. INSERT 4 rows: 2 topics × 2 langs, ~140-180 word answer,
--      schema v2 split vẫn nằm trong 1 narrative answer string
--      (ViTale KB hiện không có history vs legend column riêng).
--
-- Run:
--   docker exec -i vitale_db psql -U postgres -d vitale \
--     < scripts/insert_kb_v017.sql

BEGIN;

-- ─────────────────────────────────────────────────────────────────────────
-- 1. DELETE existing rows for the 2 target topics to avoid duplicates.
--    Idempotent — no-op nếu chưa có.
-- ─────────────────────────────────────────────────────────────────────────
DELETE FROM hanoi_knowledge
WHERE category = 'history'
  AND topic IN (
    '48 Hàng Ngang Independence Declaration 1945',
    'Đền Quán Thánh guardian spirit'
  );

-- ─────────────────────────────────────────────────────────────────────────
-- 2. INSERT 4 rows (2 topics × 2 langs, ~140-180 word each).
-- ─────────────────────────────────────────────────────────────────────────

-- VI: 48 Hàng Ngang — Nơi HCM viết Tuyên ngôn Độc lập 1945
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'history',
    '48 Hàng Ngang Independence Declaration 1945',
    'Kể về ngôi nhà số 48 Hàng Ngang — nơi Chủ tịch Hồ Chí Minh viết bản Tuyên ngôn Độc lập tháng 8-1945 — và lịch sử gắn với gia đình chủ nhân.',
    'Nhà số 48 phố Hàng Ngang (nay thuộc phường Hàng Đào, quận Hoàn Kiếm) là một trong những di tích lịch sử đặc biệt nhất của Thủ đô. Ngôi nhà ống hai mặt tiền — 48 Hàng Ngang và 35 Hàng Cân — vốn là hiệu tơ lụa Phúc Lợi lớn nhất Hà Nội những năm 1940, của vợ chồng doanh nhân yêu nước Trịnh Văn Bô và Hoàng Thị Minh Hồ. Từ ngày 21/8 đến 27/9/1945, 15 ủy viên Thường vụ Trung ương Đảng (trong đó có Trường Chinh, Phạm Văn Đồng, Lê Đức Thọ) cùng Chủ tịch Hồ Chí Minh chọn đây làm nơi ở và làm việc để chuẩn bị cho lễ khai sinh nước Việt Nam Dân chủ Cộng hòa. Trên căn phòng nhỏ tầng hai, với chiếc bàn vuông bọc da màu lá mạ và chiếc máy chữ mang từ chiến khu, Chủ tịch Hồ Chí Minh đã soạn thảo bản Tuyên ngôn Độc lập ngày 26-28/8/1945, đọc lại tại Quảng trường Ba Đình ngày 2/9/1945. Gia đình Trịnh Văn Bô hiến 5.147 lạng vàng cho Chính phủ lâm thời, vận động thêm 1.000 lạng nữa từ giới doanh nhân. Ngôi nhà được xếp hạng Di tích Lịch sử - Văn hóa Quốc gia năm 1979; tầng 1 hiện trưng bày tư liệu về Cách mạng Tháng Tám với công nghệ hologram mapping tái hiện thời khắc soạn thảo. Du khách nên kết hợp tham quan 48 Hàng Ngang với Bảo tàng Hồ Chí Minh (số 3 Ngô Quyền) và Lăng Chủ tịch trong cùng buổi sáng.',
    'vi',
    'tuyen ngon doc lap, ho chi minh, hang ngang, pho co, cach mang thang tam, 1945, trinh van bo',
    'https://vi.wikipedia.org/wiki/Nh%C3%A0_48_ph%E1%BB%91_H%C3%A0ng_Ngang,https://vi.wikipedia.org/wiki/Tuy%C3%AAn_ng%C3%B4n_%C4%90%E1%BB%99c_l%E1%BA%ADp',
    true,
    NOW()
);

-- EN: 48 Hàng Ngang
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'history',
    '48 Hàng Ngang Independence Declaration 1945',
    'Tell me about Number 48 Hàng Ngang — where President Ho Chi Minh drafted the Declaration of Independence in August 1945 — and the merchant family who owned it.',
    'Number 48 Hàng Ngang (in Hàng Đào Ward, Hoàn Kiếm District) is one of Hà Nội''s most significant national relics. The tube-house with two frontages — 48 Hàng Ngang and 35 Hàng Cân — was originally the Phúc Lợi silk shop, the largest fabric emporium in 1940s Hà Nội, owned by the patriotic bourgeois Trịnh Văn Bô and his wife Hoàng Thị Minh Hồ. From August 21 to September 27, 1945, the 15-member Central Standing Committee (including Trường Chinh, Phạm Văn Đồng, Lê Đức Thọ) and President Hồ Chí Minh took this house as their residence and workplace to prepare the founding of the Democratic Republic of Vietnam. In a small second-floor room, at a green leather-topped desk and a typewriter brought back from the wartime resistance base, Hồ Chí Minh drafted the Vietnamese Declaration of Independence between August 26-28, 1945 — read aloud at Ba Đình Square on September 2, 1945. The Trịnh Văn Bô family also donated 5,147 taels of gold (≈ 193 kg) to the Provisional Government and rallied a further 1,000 taels from Hà Nội merchants. The house was designated National Historical-Cultural Heritage in 1979; the ground floor today hosts a multimedia exhibition on the August Revolution with hologram-mapping that recreates the drafting moment. Combine the visit with Hồ Chí Minh Museum (3 Ngô Quyền) and the Mausoleum in a single morning.',
    'en',
    'declaration of independence, ho chi minh, hang ngang, old quarter, august revolution, 1945, trinh van bo',
    'https://vietnam.vnanet.vn/english/long-form/house-at-48-hang-ngang-street-from-a-modest-home-to-a-great-declaration-406978.html,https://english.hochiminh.vn/life-and-cause/in-the-house-that-uncle-ho-drafted-declaration-of-independence-1395',
    true,
    NOW()
);

-- VI: Đền Quán Thánh — Bắc trấn Thăng Long, tượng đồng 1677
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'history',
    'Đền Quán Thánh guardian spirit',
    'Kể về Đền Quán Thánh (Trấn Vũ Quán) ở góc đường Thanh Niên - Quán Thánh: thần trấn giữ phía Bắc Thăng Long, tượng đồng Huyền Thiên Trấn Vũ đúc 1677, và vị trí trong Thăng Long tứ trấn.',
    'Đền Quán Thánh (tên chữ Trấn Vũ Quán hay Chân Vũ Quán) là một trong bốn ngôi đền thờ thần của Thăng Long tứ trấn — trấn giữ phía Bắc kinh thành. Đền do vua Lý Thái Tổ cho lập năm 1010 (theo kiến trúc sư Vũ Tam Lang thì đền khởi dựng năm 1012), thờ Huyền Thiên Trấn Vũ Đại Đế — vị thần trấn quản phương Bắc với biểu tượng rắn và rùa. Năm 1474 vua Lê Thánh Tông cho di dời đền về vị trí hiện nay — góc đường Thanh Niên và phố Quán Thánh, mặt hướng Hồ Tây (phường Ba Đình). Năm 1677 đời Lê Hy Tông, nghệ nhân Vũ Công Chấn chỉ huy đúc pho tượng Huyền Thiên Trấn Vũ bằng đồng đen cao 3,96m, chu vi 8m, nặng 4 tấn — pho tượng đồng lớn thứ hai Việt Nam, hiện ngồi trên tảng đá cẩm thạch cao 1,2m trong hậu cung. Cùng năm đúc quả chuông đồng lớn cao 1,15m đặt trên gác tam quan. Năm 1842 vua Thiệu Trị đến thăm và ban tiền đúc vòng vàng đeo cho tượng. Cùng với đền Bạch Mã (Đông), đền Kim Liên (Nam), đền Voi Phục (Tây), đền Quán Thánh tạo thành hệ thống tứ trấn — được Thủ tướng xếp hạng Di tích quốc gia đặc biệt theo Quyết định 93/QĐ-TTg ngày 18/1/2022. Đến đền nên kết hợp đi bộ quanh Hồ Tây một vòng để cảm nhận không gian tứ trấn và thăm Phủ Tây Hồ ở đầu kia.',
    'vi',
    'tu tran, tran vu, huyen thien, west lake, thanh nien, 1010, 1677, le hy tong, ng xa',
    'https://vi.wikipedia.org/wiki/%C4%90%E1%BB%81n_Qu%C3%A1n_Th%C3%A1nh,https://vi.wikipedia.org/wiki/Th%C4%83ng_Long_t%E1%BB%A9_tr%E1%BA%A5n',
    true,
    NOW()
);

-- EN: Đền Quán Thánh
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (
    gen_random_uuid(),
    'history',
    'Đền Quán Thánh guardian spirit',
    'Tell me about Quán Thánh Temple (Trấn Vũ Quán) at the corner of Thanh Niên and Quán Thánh Streets: the northern guardian spirit of Thăng Long, the 1677 bronze statue, and its place in the Thăng Long tứ trấn.',
    'Quán Thánh Temple (formal name Trấn Vũ Quán, also written Chân Vũ Quán) is the northern guardian temple of the Thăng Long tứ trấn — the four sacred temples built in the four cardinal directions to protect the imperial capital from malevolent spirits. Emperor Lý Thái Tổ founded the temple in 1010 (architectural historian Vũ Tam Lang gives 1012) to honour Huyền Thiên Trấn Vũ (Xuan Wu / the Dark Warrior) — the Taoist deity of the North, whose symbolic animals are the serpent and the turtle. In 1474 Emperor Lê Thánh Tông relocated the temple to its present corner position at the junction of Thanh Niên and Quán Thánh Streets, facing West Lake (Ba Đình Ward). In 1677, during the reign of Emperor Lê Hy Tông, master bronze-caster Vũ Công Chấn from neighbouring Ngũ Xã village cast the famous bronze statue of Trấn Vũ — 3.96m tall, 8m in girth, weighing 4 metric tons — the second-largest bronze statue in Vietnam, still seated on a 1.2m marble pedestal in the rear hall. The same year produced a 1.15m bronze bell hung on the upper gate. In 1842 Emperor Thiệu Trị visited and donated gold to cast a circlet for the statue. Together with Bạch Mã (East), Kim Liên (South) and Voi Phục (West), Quán Thánh forms the tứ trấn — designated National Special Heritage under Decision 93/QĐ-TTg of 18 January 2022. Plan the visit together with a walk around West Lake to feel the tứ-trấn landscape and continue to Phủ Tây Hồ on the opposite shore.',
    'en',
    'four guardians, tran vu, xuan wu, west lake, 1010, 1677, le hy tong, ng xa bronze, taoist',
    'https://en.wikipedia.org/wiki/Qu%C3%A1n_Th%C3%A1nh_Temple',
    true,
    NOW()
);

COMMIT;
