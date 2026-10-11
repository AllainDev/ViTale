-- Dedupe hanoi_knowledge: keep longest answer per (topic, language), delete the rest
WITH ranked AS (
  SELECT id,
         ROW_NUMBER() OVER (PARTITION BY topic, language ORDER BY LENGTH(answer) DESC, id) AS rn
  FROM hanoi_knowledge
)
DELETE FROM hanoi_knowledge
WHERE id IN (SELECT id FROM ranked WHERE rn > 1);
