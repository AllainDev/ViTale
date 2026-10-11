-- =============================================================
-- V-32.40 -- 4 cultural-practice entries (Phase 3 of fill-data task)
-- =============================================================
-- V-32.40 = Phase 3 of the 2026-10-11 fill-data task.
-- Phase 1 (V-32.38) = 5 landmark stories; Phase 2 (V-32.39) = 6 cuisine.
-- Phase 3 = 4 cultural-practice / intangible-heritage entries, all in
-- 'culture' category:
--   1. Ca trù / Hát chầu văn   (UNESCO 2009)
--   2. Lễ hội Phủ Tây Hồ       (West Lake temple festival, 3rd lunar January)
--   3. Đánh đu Tết             (Northern village Tết swing tradition)
--   4. Tục xin chữ đầu năm     (Tết calligraphy ritual, broader Hà Nội ritual)
--
-- Each entry uses NEW topic-name variants so existing entries (Múa rối nước
-- Thủy Cung, Tet Nguyen Dan traditions, Hanoi calligraphers Tết streets,
-- Water puppetry múa rối nước) stay untouched.
--
-- Sources tier 1 (verified 200 OK via HEAD):
--   Ca trù / Hát chầu văn : vi+en Wikipedia
--   Phủ Tây Hồ            : vi (no en)
--   Đánh đu               : vi Wikipedia
--   Tết Nguyên Đán        : vi+en Wikipedia
--
-- Run:
--   docker cp scripts/insert_kb_v03240.sql vitale_db:/tmp/
--   docker exec -i vitale_db psql -U postgres -d vitale_db \
--     -v ON_ERROR_STOP=1 -f /tmp/insert_kb_v03240.sql
-- =============================================================

BEGIN;

-- 1a. Ca trù / Hát chầu văn (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Ca trù hát chầu văn UNESCO 2009',
  'Kể về ca trù (hát chầu văn) ở Hà Nội: loại hình nhạc cung đình miền Bắc do đào nương hát, UNESCO vinh danh 2009 — Câu lạc bộ ca trù Hà Nội duy trì nghệ thuật.',
  'Ca trù (còn gọi hát chầu văn) là loại hình nghệ thuật kết hợp nghi lễ và biểu diễn, xuất hiện từ thế kỷ XI. Hình thức: một đào nương (nữ ca sĩ) vừa hát vừa gõ phách trên trống chầu, đệm nhị và đàn đáy; một kép (nam ca sĩ) hát đối; một tài tử gõ chuông nhỏ. Ca trù từng phổ biến trong cung đình và gia đình quyền quý, sau 1954 suy giảm. UNESCO công nhận Ca trù là Di sản Văn hóa Phi vật thể cần bảo vệ khẩn cấp năm 2009. Hà Nội có Câu lạc bộ Ca trù Hoàn Kiếm hoạt động định kỳ, và một số nghệ nhân Hà Nội như NSND Thương Huyền, NSND Thanh Tòng vẫn truyền dạy thế hệ trẻ. Sân khấu ca trù Hà Nội cũng có những đêm diễn cho du khách để giữ nghệ thuật sống.',
  'ca trù, hát chầu văn, unesco 2009, nghệ thuật cung đình, đào nương, đàn đáy, hà nội cổ, club ca trù hoàn kiếm, di sản phi vật thể',
  'vi',
  'https://vi.wikipedia.org/wiki/Ca_tr%C3%B9',
  true,
  now()
);

-- 1b. Ca trù (en)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Ca tru ceremonial chamber music UNESCO 2009',
  'Tell me about Ca trù (hát chầu văn) in Hà Nội: Northern Vietnamese ceremonial chamber music with female ca sĩ (đào nương) and percussion, UNESCO 2009 — still preserved by Hà Nội clubs and artists.',
  'Ca trù (also called hát chầu văn) is an art form that combines ritual and performance, dating back to the 11th century. A performance involves a đào nương (female vocalist) who sings while tapping a trống chầu, supported by nhị and đàn đáy lutes; a kép (male singer) answers; and a tài tử gently strikes a small bell. Ca trù was once common in the royal court and noble houses, but declined after 1954. UNESCO inscribed Ca trù on the List of Intangible Cultural Heritage in Need of Urgent Safeguarding in 2009. In Hà Nội, the Câu lạc bộ Ca trù Hoàn Kiếm holds regular gatherings, and folk artists like NSND Thương Huyền and NSND Thanh Tòng pass the tradition to younger generations. Some Hà Nội venues host Ca trù nights for visitors to keep the art form alive.',
  'ca tru, hat chau van, unesco 2009, chamber music, dao nuong female vocalist, dan day lute, hanoi club, intangible heritage safeguarding',
  'en',
  'https://en.wikipedia.org/wiki/Ca_tr%C3%B9',
  true,
  now()
);

-- 2a. Lễ hội Phủ Tây Hồ (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Lễ hội Phủ Tây Hồ ngày mùng 3 tháng Giêng',
  'Kể về lễ hội Phủ Tây Hồ (quán lá, Tây Hồ, Hà Nội): mùng 3 tháng Giêng hàng năm — dâng lễ cầu may đầu năm, xem đấu cờ người, xem các trò dân gian.',
  'Phủ Tây Hồ (Thủy Đình Sơn) là ngôi đền cổ nằm trên đường Lạc Long Quân, phường Quảng An, quận Tây Hồ, tọa lạc bên bờ Hồ Tây — thờ thần Kim Quy (Thanh Xà Bạch Xà) và vua Lê Lợi. Hằng năm, lễ hội Phủ Tây Hồ diễn ra vào mùng 3 tháng Giêng âm lịch (đầu xuân) thu hút hàng vạn du khách. Trong lễ hội có nhiều hoạt động: dâng hương cầu may đầu năm, xem cờ người (thi đấu cờ tướng giữa các cao thủ), đánh trống, múa rối nước, hát ca trù, và thi các trò dân gian. Đặc biệt nghi thức rước nước từ Hồ Tây mang vào đền là linh hồn của lễ hội. Phủ Tây Hồ là di tích lịch sử văn hóa cấp quốc gia, là một trong những lễ hội đầu xuân quan trọng nhất Hà Nội.',
  'phủ tây hồ, thủy đình sơn, kim quy, lê lợi, lễ hội mùng 3 tháng giêng, cờ người, rước nước hồ tây, quảng an, di tích quốc gia, lễ hội đầu xuân',
  'vi',
  'https://vi.wikipedia.org/wiki/Ph%E1%BB%A7_T%C3%A2y_H%E1%BB%93',
  true,
  now()
);

-- 2b. Phu Tay Ho festival (en, omitted en URL because no dedicated en wiki)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Phu Tay Ho West Lake temple festival lunar January 3',
  'Tell me about the Phủ Tây Hồ festival (West Lake, Hà Nội) held every year on the 3rd day of lunar January: long-standing spring festival with incense offerings, live human chess (cờ người) and water-from-West-Lake ceremony.',
  'Phủ Tây Hồ (formally Thủy Đình Sơn) is an ancient shrine on Lạc Long Quân street, Quảng An ward, Tây Hồ district, on the shore of West Lake — dedicated to the Kim Quy deity (a golden turtle spirit) and to king Lê Lợi. Each year, the Phủ Tây Hồ festival is held on the 3rd day of lunar January (early spring), drawing tens of thousands of visitors. The festival features incense offerings for a lucky year, performances of cờ người (human chess — costumed players acting as pieces on a board game), drummers, water-puppetry, ca trù singing and traditional folk games. The ceremonial procession of water from West Lake carried into the shrine is the soul of the festival. The shrine is a national cultural heritage site and the festival is among the most important spring rituals in Hà Nội.',
  'phu tay ho, thuy dinh son, kim quy, le loi, lunar january 3 festival, co nguoi human chess, west lake procession, quang an ward, national heritage hanoi',
  'en',
  'https://vi.wikipedia.org/wiki/Ph%E1%BB%A7_T%C3%A2y_H%E1%BB%93',
  true,
  now()
);

-- 3a. Đánh đu Tết (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Đánh đu Tết làng Bột Thượng Hà Nội',
  'Kể về đánh đu truyền thống trong Tết ở các làng Bắc Bộ, kể cả ngoại thành Hà Nội: cột đu cao, đu lên trời cao, hội làng có giải đu, múa hát theo nhịp đu.',
  'Đánh đu là tục lệ Tết phổ biến ở các làng Bắc Bộ, kể cả ngoại thành Hà Nội, đặc biệt trong ba ngày đầu xuân. Cột đu cao 8-12m, dựng bằng tre hoặc gỗ, có đỉnh đu trên cùng — người chơi bay lên cao khi đu, có thể lộn mèo, ngồi xổm. Ở làng Bột Thượng (Hoài Đức, Hà Nội), đánh đu là tục lệ quanh năm nhưng cao điểm vẫn là Tết Nguyên Đán với giải đu làng trai tráng vào mùng 5-6 tháng Giêng. Trên nhịp đu, các cô gái hát dân ca (làn điệu hát đu, ví dặm, quan họ), người đu đáp nhịp chân, hát đối đáp với nhau. Hội thi đu có giải thưởng bánh trái, kẹo mứt — vui vào xuân. Tục này phản ánh ước nguyện bay lên cao, đón xuân tốt lành.',
  'đánh đu, tết nguyên đán, làng bột thượng hoài đức, cột đu tre, hát ví dặm, hát quan họ, hội thi đu, trai tráng, mùng 5 tháng giêng',
  'vi',
  'https://vi.wikipedia.org/wiki/%C4%90%C3%A1nh_%C4%91u',
  true,
  now()
);

-- 3b. Tet swing tradition (en, no en wiki with Vietnam context; omitted)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Tet Swing danh du village tradition lunar January',
  'Tell me about the Tết đánh đu (Tết swing) tradition in Northern Việt Nam villages including Hà Nội outskirts: bamboo poles 8-12m tall, swinging high to traditional folk songs (ví, dặm, quan họ), village championships on mùng 5-6 lunar January.',
  'Tết đánh đu (Tết swinging) is a popular Tết tradition across Northern Việt Nam villages, including Hà Nội outskirts, especially during the first three days of the new year. The swing frame is a tall bamboo or wooden pole (8–12 m high) with a top crosspiece from which the swing seat hangs — players swing high, sometimes somersaulting. In Bột Thượng village (Hoài Đức, Hà Nội) the tradition runs year-round but peaks during Tết with championships on the 5th-6th day of lunar January. As the swing arcs, the village girls sing folk melodies (ví dặm, quan họ), and the swinger answers or syncs his moves to the rhythm. The village championship offers prizes of cakes and fruit — a joyful start to spring. The custom reflects a wish to rise high and greet the new year well.',
  'tet swing tradition, danh du tet, bamboo swing pole, vi dam folk song, quan ho, bot thuong hoai duc, lunar january 5 championship, hanoi outskirts village, rising into spring',
  'en',
  'https://vi.wikipedia.org/wiki/%C4%90%C3%A1nh_%C4%91u',
  true,
  now()
);

-- 4a. Tục xin chữ đầu năm Hà Nội (vi)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Tục xin chữ đầu năm phố Hàng Bông Hà Nội',
  'Kể về tục xin chữ đầu năm ở Hà Nội: đám đông trước Văn Miếu và phố Hàng Bông mùng 1 Tết, các cụ đồ tặng chữ thư pháp cầu may mắn, gia đoạt tài, sức khoẻ.',
  'Tục xin chữ đầu năm là một trong những tục lục Tết Nguyên Đán đặc sắc nhất ở Hà Nội. Mùng 1 Tết, hàng nghìn người đổ về khu Văn Miếu - Quốc Tử Giám và phố Hàng Bông — nơi quy tụ hàng chục cụ đồ già cầm bút viết thư pháp Hán Nôm tặng chữ miễn phí cho du khách. Mỗi chữ được nhiều người xin: chữ Phúc (may mắn), chữ Lộc (phúc lộc), chữ Thọ (trường thọ), chữ An (bình an), chữ Hỷ (niềm vui), chữ Tâm (tâm hồn). Chữ viết dạng thư pháp trên giấy đỏ, có khi bằng phấn vẽ trên nền gạch. Người xin chữ treo chữ trong nhà cả năm, vừa cầu may vừa trang trí. Trải qua hơn một thế kỷ, phố Hàng Bông (nay là phố Hàng Bông, Hoàn Kiếm) vẫn giữ tục này mỗi dịp Tết Nguyên Đán.',
  'xin chữ đầu năm, thư pháp viết chữ, hàng bông, văn miếu quốc tử giám, chữ phúc lộc thọ, cụ đồ già, tết nguyên đán, tục lục tết hà nội',
  'vi',
  'https://vi.wikipedia.org/wiki/T%E1%BA%BFt_Nguy%C3%AAn_%C4%90%C3%A1n',
  true,
  now()
);

-- 4b. Tet calligraphy Hà Nội (en)
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (
  gen_random_uuid(),
  'culture',
  'Xin chu Vietnamese calligraphy Hà Nội New Year ritual',
  'Tell me about the Hà Nội Tết calligraphy tradition: thousands gather at Văn Miếu and Hàng Bông street, where elderly calligraphers write Hán-Nôm words (Phúc-Lộc-Thọ) on red paper, given as the most meaningful New Year wish.',
  'The Tết "xin chữ" tradition is one of Hà Nội''s most distinctive Lunar New Year customs. On mùng 1 (the first day) of Tết, thousands of people gather at the Văn Miếu - Quốc Tử Giám complex and along Hàng Bông street, where dozens of elderly calligraphers sit at low tables and write Hán-Nôm calligraphy, given freely as New Year wishes. Popular characters include Phúc (blessing), Lộc (prosperity), Thọ (longevity), An (peace), Hỷ (happiness) and Tâm (heart). The calligraphies are often written in red ink on red paper, or with chalk on brick walls. People take their chosen character home and display it inside for a year — both as decoration and a wish for the year ahead. The tradition has run for more than a century on Hàng Bông street (Hoàn Kiếm district) and remains a defining ritual of Hà Nội Tết.',
  'xin chu tet, vietnamese calligraphy, han nom red paper, hang bong street, van mieu, phuc loc tho characters, tet wishes, hanoi tradition 19th century',
  'en',
  'https://en.wikipedia.org/wiki/Tet',
  true,
  now()
);

COMMIT;
