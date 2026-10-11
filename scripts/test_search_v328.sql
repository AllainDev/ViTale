-- Simulate what new code does for Q3: strip stop-words from "Dây đeo eo truyền thống của phụ nữ Hà Nội xưa là gì?"
-- Step 1: Original tokens (lowercase, after f_unaccent):
-- 'day' | 'deo' | 'eo' | 'truyen' | 'thong' | 'cua' | 'phu' | 'nu' | 'ha' | 'noi' | 'xua' | 'la' | 'gi'
-- After ViStopWords strip (cua, la, gi are stopwords):
-- kept: day deo eo truyen thong phu nu ha noi xua (10 tokens > 3, OR-mode)
-- to_tsquery literal: 'day | deo | eo | truyen | thong | phu | nu | ha | noi | xua'

-- AND-mode (won't be selected since >3 tokens) for comparison
SELECT 'AND-mode Q3' AS test, topic, ts_rank(search_vector, q) AS rank
FROM hanoi_knowledge,
     websearch_to_tsquery('simple', f_unaccent_immutable('day deo eo truyen thong cua phu nu ha noi xua la gi')) q
WHERE is_active=true AND language='vi' AND search_vector @@ q
ORDER BY rank DESC LIMIT 3;

-- OR-mode (simulating new code)
SELECT 'OR-mode Q3 stripped' AS test, topic, ts_rank(search_vector, q) AS rank
FROM hanoi_knowledge,
     to_tsquery('simple', f_unaccent_immutable('day | deo | eo | truyen | thong | phu | nu | ha | noi | xua')) q
WHERE is_active=true AND language='vi' AND search_vector @@ q
ORDER BY rank DESC LIMIT 5;
