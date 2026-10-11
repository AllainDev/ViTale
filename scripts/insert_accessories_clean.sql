-- Cleanup any leftover accessories rows before re-insert (safe idempotent re-run)
DELETE FROM hanoi_knowledge WHERE topic IN (
    'Ruột tượng dây đeo eo Hà Nội xưa',
    'Áo dài Lemur Cát Tường 1934',
    'Nón lá conical hat Vietnamese history'
);

-- Ruột tượng — vi
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES
(gen_random_uuid(), 'culture', 'Ruột tượng dây đeo eo Hà Nội xưa',
 'Ke ve Ruột tượng dây đeo eo Hà Nội xưa va y nghia lich su?',
 'Hà Nội thập niên 1920-1940, phụ nữ Bắc Bộ mặc áo tứ thân + yếm + váy đụp và thắt ngang eo chiếc ruột tượng - một bao lụa hình ống dài 80-100cm, có dây rút hai đầu. Bên trong đựng tiền, gương nhỏ, khăn tay - vì thời đó phụ nữ chưa có túi xách. Đến thời Nguyễn 1802-1945, ruột tượng dần thành trang sức - thêu hoa văn, màu sắc tươi sáng đỏ hồng vàng làm điểm nhấn trên nền trầm của áo tứ thân và yếm. Nhà thơ Vũ Đình Liên đã viết ba cái đẹp thắt đáy lưng ong - ý chiếc dây đai tạo nên vóc dáng thon thả phụ nữ Bắc Bộ. Ngày nay mua áo tứ thân ở chợ Bát Tràng hoặc Hàng Mã sẽ thấy phiên bản hiện đại - dây eo lụa có thắt nơ. Đó chính là phụ kiện mà cô bé 3D Hà Nội đang đeo.',
 'vi', 'phu kien vi',
 'https://vi.wikipedia.org/wiki/%C3%81o_t%E1%BB%A9_th%C3%A2n',
 true, NOW());

-- Ruột tượng — en
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES
(gen_random_uuid(), 'culture', 'Ruột tượng dây đeo eo Hà Nội xưa',
 'Tell me about Ruột tượng dây đeo eo Hà Nội xưa',
 'In 1920s-1940s Hà Nội, Northern Vietnamese women wore the four-panel áo tứ thân with a yếm bodice underneath, a dark váy đụp skirt, and — most distinctively — a ruột tượng (silk waist-sash with a hidden pocket) tied around the waist. This 80-100 cm silk tube had drawstrings at both ends and stored money, a small mirror, and a handkerchief — essentials in an era before handbags. By the Nguyễn dynasty era (1802-1945) the practical purpose faded, and the ruột tượng became pure ornament: embroidered florals in bright red, pink, or yellow contrasting against the muted áo tứ thân. Poet Vũ Đình Liên wrote "ba cái đẹp thắt đáy lưng ong" — three beautiful things cinch the waist of a bee — celebrating how this sash shaped the slender silhouette of Northern women. Today, when you buy a four-panel áo tứ thân at Bát Tràng market or phố Hàng Mã, you''ll see its modern descendant: a colorful silk ribbon tied in a bow — exactly the accessory on your 3D doll in the photo.',
 'en', 'accessory en',
 'https://baomoi.com/ao-tu-than-ve-dep-duyen-dang-bieu-tuong-thoi-trang-viet-nam-c52243687.epi,https://en.wikipedia.org/wiki/Y%E1%BA%BFm',
 true, NOW());

-- Áo dài Lemur Cát Tường — vi
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES
(gen_random_uuid(), 'culture', 'Áo dài Lemur Cát Tường 1934',
 'Ke ve Áo dài Lemur Cát Tường 1934 va y nghia lich su?',
 'Sài Gòn 1934, họa sĩ trẻ Nguyễn Cát Tường vừa tốt nghiệp Cao đẳng Mỹ thuật Đông Dương khóa 4. Trên báo Phong Hóa số 90 ra ngày 23 tháng 3 năm 1934, ông vẽ chiếc áo dài cải từ áo ngũ thân - kiểu áo mà chúa Nguyễn Phúc Khoát đã định năm 1744 dựa trên trang phục nhà Minh. Lemur giữ chỉ 2 vạt chấm gót, eo nhấn nhẹ ôm sát cơ thể. Dư luận ồ lên gọi là khiêu khích. Nhưng 1935 Lemur đi xuyên Việt giới thiệu áo với giá bình dân - các bà các cô đổ xô may. Họa sĩ Lê Phổ tiếp tục chỉnh sửa. Chiếc áo dài tím vàng trên búp bê Hà Nội chính là hồn Việt trộn phong cách Âu Tây mà nghệ sĩ Sơn Tây tạo ra. 90 năm sau, áo dài vẫn niềm tự hào Việt. Muốn may áo chuẩn Hà Nội - ghé áo dài Minh Hằng ở phố Bát Đàn.',
 'vi', 'phu kien vi',
 'https://vi.wikipedia.org/wiki/%C3%81o_d%C3%A0i_Vi%E1%BB%87t_Nam,https://vi.wikipedia.org/wiki/Lemur_C%C3%A1t_T%C6%B0%E1%BB%9Dng',
 true, NOW());

-- Áo dài Lemur Cát Tường — en
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES
(gen_random_uuid(), 'culture', 'Áo dài Lemur Cát Tường 1934',
 'Tell me about Áo dài Lemur Cát Tường 1934',
 'In 1934 Sài Gòn, painter Nguyễn Cát Tường (pen name Lemur) — fresh from graduating the École des Beaux-Arts de l''Indochine (class of 1928-1933) — unveiled a modernized áo dài on báo Phong Hóa issue 90 (23 March 1934). The garment evolved from the five-panel áo ngũ thân (formalized by Lord Nguyễn Phúc Khoát in 1744, based on Ming dynasty dress). Lemur simplified it to just two panels falling to the ankle, with a fitted waist following the body''s curves. Critics called it scandalous; women''s groups objected. But in 1935 Lemur toured Vietnam promoting the dress at affordable prices — women flocked to tailors. Painter Lê Phổ refined the form further. The violet-yellow áo dài on the 3D doll blends Vietnamese heritage with Western tailoring, designed by a Sơn Tây artist nine decades ago. To get one tailored in Hà Nội today, visit áo dài Minh Hằng on phố Bát Đàn — the Old Quarter''s most venerable atelier.',
 'en', 'accessory en',
 'https://vi.wikipedia.org/wiki/%C3%81o_d%C3%A0i_Vi%E1%BB%87t_Nam,https://en.wikipedia.org/wiki/%C3%81o_d%C3%A1i',
 true, NOW());

-- Nón lá — vi
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES
(gen_random_uuid(), 'culture', 'Nón lá conical hat Vietnamese history',
 'Ke ve Nón lá conical hat Vietnamese history va y nghia lich su?',
 'Muốn hiểu văn hóa Việt, hãy nhìn chiếc nón lá treo sau xe đạp của các bà các mẹ Hà Nội. Chiếc nón có hành trình hơn 3.000 năm — từ hình chạm khắc trên trống đồng Ngọc Lũ thời tiền sử đến triều Trần thế kỷ 13, nơi Chu Khứ Phi năm 1178 ghi chép chiếc loa lạp của người Việt. Ngày nay, làng Chuông thuộc Thanh Oai Hà Nội còn giữ nghề nón truyền thống - dệt lá cọ thành vành, khâu với 16 nan tre mảnh - mỗi chiếc hoàn thành trong 1 giờ và đội được 30 năm. Ghé phố Hàng Ngang mua một chiếc nón nghiêng vàng rơm. Trời nắng chói? Nghiêng nón về phía bạn đồng hành. Đó là phép lịch sự từ thời Lý còn sống đến nay giữa lòng Hà Nội.',
 'vi', 'phu kien vi',
 'https://vi.wikipedia.org/wiki/N%C3%B3n_l%C3%A1',
 true, NOW());

-- Nón lá — en
INSERT INTO hanoi_knowledge (id, category, topic, question, answer, language, keywords, source, is_active, created_at) VALUES
(gen_random_uuid(), 'culture', 'Nón lá conical hat Vietnamese history',
 'Tell me about Nón lá conical hat Vietnamese history',
 'The conical leaf hat (nón lá) is one of Vietnam''s most iconic symbols, with a 3,000-year history. The earliest depictions appear on the Ngọc Lũ bronze drum (3000-2500 BCE). Vietnamese scholar Chu Khứ Phi first documented the loa lạp (spiral hat) in 1178, and the hat became standardized during the Trần dynasty (13th century). Today, the village of Chuông in Thanh Oai district (Hà Nội) still handcrafts traditional hats: weavers stitch palm leaves into shape, then sew them onto 16 thin bamboo strips. Each hat takes about 1 hour to complete and lasts 30 years. Visit phố Hàng Ngang to buy one, often finished with a yellow-straw brim. When the sun burns hot, tip your hat toward a companion to share the shade — this polite custom of sharing nón dates back to the Lý dynasty. The cone-shaped silhouette you''ll see on any Hà Nội street belongs to this thousand-year tradition.',
 'en', 'accessory en',
 'https://vi.wikipedia.org/wiki/N%C3%B3n_l%C3%A1',
 true, NOW());

SELECT topic, language, LENGTH(answer) FROM hanoi_knowledge WHERE topic IN ('Ruột tượng dây đeo eo Hà Nội xưa', 'Áo dài Lemur Cát Tường 1934', 'Nón lá conical hat Vietnamese history') ORDER BY topic, language;
