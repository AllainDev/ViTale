-- DA THAY: noi dung 4 dong duoi day da duoc viet lai ngan + sua sai trong migration
-- 20261016000000_ShortenAccessoryStories. KHONG chay lai script nay (se ghi de ban sai cu).

-- V-32.9e: Realign KB accessory content with avatar's ACTUAL accessories.
--
-- Background: V-32.9 / V-32.9b / V-32.9d shipped with 3 accessory hot-zones
-- (`hat`, `ao`, `dayDeoEo`) referencing "nón lá + áo dài + dây đeo eo". User
-- screenshot (2026-10-09 14:53) showed the avatar Nàng Tấm actually wears
-- `nón ba tầm` (3-layer conical) + `áo tứ thân` (4-panel traditional dress).
-- Drop dayDeoEo hot-zone; replace KB rows with the two new accessories.
--
-- WHAT THIS SCRIPT DOES
--  1. DELETE 6 old accessory rows (3 topics x 2 langs) by exact topic match.
--  2. INSERT 4 new rows (2 topics x 2 langs):
--     - `Nón ba tầm Bắc Bộ three-tier conical hat` (vi + en, ~120 words each)
--     - `Áo tứ thân Bắc Bộ four-panel traditional dress` (vi + en, ~120 words each)
--
-- SOURCES (per AGENTS.md rule "Wikipedia vi/en as primary reference"):
--  - vi.wikipedia.org/wiki/Nón_ba_tầm
--  - vi.wikipedia.org/wiki/Áo_tứ_thân
--  - en.wikipedia.org/wiki/Non_ba_tam (redirect target)
--  - en.wikipedia.org/wiki/Áo_tứ_thân
--
-- Encoding: UTF-8 no-BOM. Run via:
--   $ docker cp insert_accessories_v329e.sql vitale_db:/tmp/
--   $ docker exec vitale_db psql -U postgres -d vitale_db -f /tmp/insert_accessories_v329e.sql

-- ─────────────────────────────────────────────────────────────────────────
-- 1. DELETE OLD accessory rows (no FK constraints on this table per inspect).
-- ─────────────────────────────────────────────────────────────────────────
BEGIN;

DELETE FROM hanoi_knowledge WHERE topic IN (
    'Nón lá conical hat Vietnamese history',
    'Áo dài Lemur Cát Tường 1934',
    'Ruột tượng dây đeo eo Hà Nội xưa'
);

-- ─────────────────────────────────────────────────────────────────────────
-- 2. INSERT 4 NEW rows (2 topics × 2 langs).
-- ─────────────────────────────────────────────────────────────────────────

-- VI: Nón ba tầm
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (gen_random_uuid(), 'culture', 'Nón ba tầm Bắc Bộ three-tier conical hat', 'Kể về Nón ba tầm Bắc Bộ three-tier conical hat và vì sao nó đi cùng áo tứ thân trong đời sống phố cổ Hà Nội?', 'Nón ba tầm là kiểu nón quai thao có ba tầng vành: vành ngoài rộng che nắng mưa, vành giữa tạo dáng cân đối, vành trong ôm sát đỉnh đầu — kết cấu ba lớp giúp nón đứng vững khi gió và phân tán lực khi đội cả ngày. Chất liệu chính là lá tầm vông (giang) phơi khô, nhuộm đen bóng bằng nhựa cây, dệt khít với 16 nan tre vầu mảnh nhưng dẻo. Phụ nữ Bắc Bộ thập niên 1920-1940 đội nón ba tầm khi ra phố, đi chợ, viếng đền — luôn kết hợp với áo tứ thân bốn thân vải, yếm bên trong và váy đụp thâm. Khác với nón lá đồng bằng (một tầng vành nhỏ dùng đi nắng nhẹ), nón ba tầm mang tính lễ phục — đội kèm dải lụa buộc dưới cằm, nghiêng nhẹ về phía người đối diện khi chào. Ngày nay ở phố cổ Hà Nội, hình ảnh cô gái Quan họ đội nón ba tầm gắn liền với tà áo tứ thân tím đã thành biểu tượng văn hóa Bắc Bộ. Nguồn: vi.wikipedia.org/wiki/Nón_ba_tầm.', 'vi', 'phu kien non ba tam vi', 'https://vi.wikipedia.org/wiki/N%C3%B3n_quai_thao,https://vi.wikipedia.org/wiki/N%C3%B3n_ba_t%E1%BA%A7m', true, NOW());

-- EN: Nón ba tầm
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (gen_random_uuid(), 'culture', 'Nón ba tầm Bắc Bộ three-tier conical hat', 'Tell me about the Nón ba tầm Bắc Bộ three-tier conical hat and its place beside the áo tứ thân in Hà Nội old-quarter life.', 'The nón ba tầm is a three-tier nón quai thao (conical hat) characteristic of Bắc Bộ (Northern Vietnam): the outer wide brim sheds sun and rain; the middle tier shapes the silhouette; the inner tier hugs the crown — three stacked layers distribute weight and let the hat stay put through a full market day. It is woven from tầm vông (a wild bamboo-palm leaf) cured black with plant resin, stitched tightly onto sixteen fine yet flexible vầu bamboo ribs. Bắc Bộ women of the 1920s-1940s paired the nón ba tầm with the áo tứ thân (four-panel dress), a yếm bodice, and a dark váy đụp skirt — the canonical Northern set distinguished from the simpler single-tier nón lá of the Mekong Delta. Tilted slightly toward the person you greet, the nón ba tầm signaled refinement in formal visits to the đền (temple) or during quan họ folk-singing exchanges. Today the image of a Quan họ girl in nón ba tầm and purple áo tứ thân on Hà Nội''s phố cổ is the visual shorthand for Northern heritage, two centuries older than the Lemur áo dài that would later replace the tứ thân in 1934. Source: en.wikipedia.org/wiki/Non_ba_tam.', 'en', 'accessory non ba tam en', 'https://en.wikipedia.org/wiki/Non_quai_thao,https://en.wikipedia.org/wiki/N%C3%B3n_quai_thao', true, NOW());

-- VI: Áo tứ thân
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (gen_random_uuid(), 'culture', 'Áo tứ thân Bắc Bộ four-panel traditional dress', 'Kể về Áo tứ thân Bắc Bộ four-panel traditional dress — bốn thân vải buộc ngang eo không tay áo — và vai trò của nó trước khi áo dài Lemur ra đời 1934.', 'Áo tứ thân là trang phục truyền thống Bắc Bộ gồm bốn thân vải (hai thân trước + hai thân sau) may liền nhau dưới nách, KHÔNG có tay áo, mặc cùng yếm che ngực bên trong và váy đụp màu thâm bên dưới. Hai vạt áo trước buộc ngang eo bằng dải lụa hoặc ruột tượng (ống lụa có túi nhỏ), để hở yếm phía trên — đây là chi tiết tạo nên nét đặc trưng Bắc Bộ mà áo dài của Lemur 1934 sau này thay thế bằng đường cong liền kín đáo hơn. Chất liệu phổ biến thập niên 1920-1940 là lụa đo (lụa mỏng) hoặc the (coton dệt thô) màu tím, xanh lam, nâu. Giai đoạn cực thịnh cuối thế kỷ 19 đầu thế kỷ 20, áo tứ thân là trang phục chính thức của phụ nữ miền Bắc từ ngoài chợ đến lễ hội đình đám; đặc biệt Quan họ Bắc Ninh nổi tiếng với áo tứ thân tím cài nút bạc. Sau khi Lemur cải tiến áo dài năm 1934-1935, áo tứ thân dần lui về vai trò lễ phục Quan họ và trang phục di sản trong tour du lịch phố cổ Hà Nội. Nguồn: vi.wikipedia.org/wiki/Áo_tứ_thân.', 'vi', 'phu kien ao tu than vi', 'https://vi.wikipedia.org/wiki/%C3%81o_t%E1%BB%A9_th%C3%A2n,https://vi.wikipedia.org/wiki/Y%E1%BA%BFm', true, NOW());

-- EN: Áo tứ thân
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES (gen_random_uuid(), 'culture', 'Áo tứ thân Bắc Bộ four-panel traditional dress', 'Tell me about the Áo tứ thân Bắc Bộ four-panel traditional dress — four-panelled, sleeveless, tied at the waist — and its place in Bắc Bộ dress before Lemur''s 1934 áo dài.', 'The áo tứ thân (literally "four-body dress") was the canonical Northern Vietnamese woman''s garment from the late 19th to the early 20th century. It consists of four panels of fabric — two at the front, two at the back — sewn together under the arms into a sleeveless tunic. Worn over a yếm (square bodice) and a dark váy đụp skirt, the two front panels were tied across the waist with a silk sash or a ruột tượng (silk pocket-tube), leaving the yếm visible above the tie. Common fabrics were fine lụa đo (sheer silk) or home-woven the (cotton) in plum, indigo, or earth tones. Through the 1920s-1930s the áo tứ thân was everyday formal wear for Bắc Bộ women — from market trips to đình đám village festivals — and the Quan họ folk-singers of Bắc Ninh province became iconic for their plum-coloured tứ thân with silver-button fastenings. After painter Nguyễn Cát Tường (pen name Lemur) modernized the áo dài in 1934-1935, the tứ thân receded into ceremonial Quan họ costume and heritage-tourism attire still seen on the streets of Hà Nội''s Old Quarter today. Source: en.wikipedia.org/wiki/Áo_tứ_thân.', 'en', 'accessory ao tu than en', 'https://en.wikipedia.org/wiki/%C3%81o_t%E1%BB%A9_th%C3%A2n', true, NOW());

COMMIT;
