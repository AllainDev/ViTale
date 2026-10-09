-- V3-22: fake data for the LOCAL load-test DB only (vitale_lt_db). 6 provinces x 5 published spots.
-- ASCII only. Do not run against production.
INSERT INTO regions (id, name, slug, sort_order, is_active, created_at, province_code)
SELECT gen_random_uuid(), 'LT Province ' || c, 'lt-province-' || c, 0, true, now(), c
FROM unnest(ARRAY['01','79','48','46','31','56']) AS c
ON CONFLICT DO NOTHING;

INSERT INTO checkpoints (id, name, name_vi, latitude, longitude, radius, region_id, region, is_active, is_published,
                         place_type, sort_order, created_at, summary_en, summary_vi, story_en, story_vi, slug)
SELECT gen_random_uuid(), 'LT Spot ' || r.province_code || '-' || i, 'Diem thu ' || r.province_code || '-' || i,
       16 + i * 0.01, 106 + i * 0.01, 300, r.id, r.name, true, true, 'spot', i, now(),
       'Load test summary', 'Tom tat thu tai', repeat('Load test story. ', 60), repeat('Cau chuyen thu tai. ', 60),
       'lt-spot-' || r.province_code || '-' || i
FROM regions r CROSS JOIN generate_series(1, 5) AS i
WHERE r.slug LIKE 'lt-province-%'
ON CONFLICT DO NOTHING;
