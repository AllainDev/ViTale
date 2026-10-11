-- Inspect 'simple' config
SELECT cfgname, cfgsnamespace::regnamespace AS namespace FROM pg_ts_config WHERE cfgname = 'simple';
-- Show what f_unaccent_immutable produces
SELECT f_unaccent_immutable('Chỉ cho tôi về nón lá truyền thống Việt Nam') AS cleaned_q;
-- Show websearch_to_tsquery parse
SELECT websearch_to_tsquery('simple', f_unaccent_immutable('Chỉ cho tôi về nón lá truyền thống Việt Nam')) AS tsq;
-- Show tsvector of doc that should match
SELECT to_tsvector('simple', f_unaccent_immutable('Muốn hiểu văn hóa Việt, hãy nhìn chiếc nón lá treo sau xe đạp của các bà các mẹ Hà Nội. Chiếc nón có hành trình hơn 3.000 năm — từ hình chạm khắc trên trống đồng Ngọc Lũ thời tiền sử đến triều Trần thế kỷ 13, nơi Chu Khứ Phi năm 1178 ghi chép chiếc loa lạp của người Việt. Ngày nay, làng Chuông thuộc Thanh Oai Hà Nội còn giữ nghề nón truyền thống - dệt lá cọ thành vành, khâu với 16 nan tre mảnh - mỗi chiếc hoàn thành trong 1 giờ và đội được 30 năm. Ghé phố Hàng Ngang mua một chiếc nón nghiêng vàng rơm. Trời nắng chói? Nghiêng nón về phía bạn đồng hành.')) AS doc_vec;
-- Show match between tsquery and tsvector
SELECT websearch_to_tsquery('simple', f_unaccent_immutable('Chỉ cho tôi về nón lá truyền thống Việt Nam')) @@
       to_tsvector('simple', f_unaccent_immutable('Muốn hiểu văn hóa Việt, hãy nhìn chiếc nón lá treo sau xe đạp của các bà các mẹ Hà Nội')) AS matches;
-- Try with simpler query
SELECT websearch_to_tsquery('simple', f_unaccent_immutable('nón lá')) AS simple_tsq;
SELECT websearch_to_tsquery('simple', f_unaccent_immutable('nón lá')) @@
       to_tsvector('simple', f_unaccent_immutable('Muốn hiểu văn hóa Việt, hãy nhìn chiếc nón lá treo sau xe đạp của các bà các mẹ Hà Nội')) AS simple_match;
