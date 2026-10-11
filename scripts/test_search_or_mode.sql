-- Simulate new code: strip Vietnamese stop-words, OR mode for >3 tokens
SELECT 'Q1: nón lá' AS test, topic, ts_rank_cd(search_vector, q) AS rank
FROM hanoi_knowledge,
     to_tsquery('simple', f_unaccent_immutable('non | la | truyen | thong | viet | nam')) q
WHERE is_active=true AND language='vi' AND search_vector @@ q
ORDER BY rank DESC LIMIT 3;

SELECT 'Q3: dây đeo eo' AS test, topic, ts_rank_cd(search_vector, q) AS rank
FROM hanoi_knowledge,
     to_tsquery('simple', f_unaccent_immutable('day | deo | eo | truyen | thong | phu | nu | ha | noi | xua')) q
WHERE is_active=true AND language='vi' AND search_vector @@ q
ORDER BY rank DESC LIMIT 3;

SELECT 'Q7: Hàng Bông' AS test, topic, ts_rank_cd(search_vector, q) AS rank
FROM hanoi_knowledge,
     to_tsquery('simple', f_unaccent_immutable('pho | hang | bong | chuyen | gi')) q
WHERE is_active=true AND language='vi' AND search_vector @@ q
ORDER BY rank DESC LIMIT 3;

SELECT 'Q10: rối nước' AS test, topic, ts_rank_cd(search_vector, q) AS rank
FROM hanoi_knowledge,
     to_tsquery('simple', f_unaccent_immutable('mua | roi | nuoc | doi | khi | nao')) q
WHERE is_active=true AND language='vi' AND search_vector @@ q
ORDER BY rank DESC LIMIT 3;
