-- Test exact retrieval for each test question
SELECT 'Q1: nón lá' AS test, topic, ts_rank(search_vector, q) AS rank
FROM hanoi_knowledge, websearch_to_tsquery('simple', f_unaccent_immutable('Chỉ cho tôi về nón lá truyền thống Việt Nam')) q
WHERE is_active=true AND language='vi' AND search_vector @@ q
ORDER BY rank DESC LIMIT 3;

SELECT 'Q2: Lemur' AS test, topic, ts_rank(search_vector, q) AS rank
FROM hanoi_knowledge, websearch_to_tsquery('simple', f_unaccent_immutable('Kể về áo dài Lemur Cát Tường')) q
WHERE is_active=true AND language='vi' AND search_vector @@ q
ORDER BY rank DESC LIMIT 3;

SELECT 'Q3: dây đeo eo' AS test, topic, ts_rank(search_vector, q) AS rank
FROM hanoi_knowledge, websearch_to_tsquery('simple', f_unaccent_immutable('Dây đeo eo truyền thống của phụ nữ Hà Nội xưa là gì?')) q
WHERE is_active=true AND language='vi' AND search_vector @@ q
ORDER BY rank DESC LIMIT 3;

SELECT 'Q7: Hàng Bông' AS test, topic, ts_rank(search_vector, q) AS rank
FROM hanoi_knowledge, websearch_to_tsquery('simple', f_unaccent_immutable('Phố Hàng Bông có chuyện gì?')) q
WHERE is_active=true AND language='vi' AND search_vector @@ q
ORDER BY rank DESC LIMIT 3;

SELECT 'Q10: rối nước' AS test, topic, ts_rank(search_vector, q) AS rank
FROM hanoi_knowledge, websearch_to_tsquery('simple', f_unaccent_immutable('Múa rối nước ra đời từ khi nào?')) q
WHERE is_active=true AND language='vi' AND search_vector @@ q
ORDER BY rank DESC LIMIT 3;
