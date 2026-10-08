-- V3-18: bao cao du lieu khu vuc / diem check-in. CHI DOC (SELECT), khong sua gi.
-- Chay: docker cp scripts/audit-locations.sql vitale_db:/tmp/a.sql
--       docker exec vitale_db psql -U postgres -d vitale_db -f /tmp/a.sql
-- Tam tinh lay tu frontend/src/data/vnMap34.json (chieu Mercator nguoc, giong provinceCentroid()).

\echo '== 1. Khu vuc chua co province_code =='
SELECT id, name, slug FROM regions WHERE province_code IS NULL ORDER BY name;

\echo '== 2. province_code khong thuoc 34 tinh =='
WITH p(code, lat, lng) AS (VALUES
  ('TQ', 22.4729, 105.1118), ('CB', 22.7357, 106.0702), ('LC', 22.3935, 103.1730), ('LCAI', 22.0583, 104.2982),
  ('TN', 22.0083, 105.8462), ('DB', 21.7895, 102.9658), ('LS', 21.8395, 106.6076), ('SL', 21.1876, 104.0877),
  ('PT', 21.0242, 105.2937), ('BN', 21.3179, 106.4324), ('QN', 21.2395, 107.2392), ('HN', 20.9896, 105.6963),
  ('HP', 20.8826, 106.4543), ('HY', 20.6243, 106.2639), ('NB', 20.3245, 106.0433), ('TH', 20.0494, 105.3308),
  ('NA', 19.2388, 104.9316), ('HT', 18.2882, 105.7232), ('QT', 17.2327, 106.5233), ('HUE', 16.3312, 107.5020),
  ('DN', 15.6528, 107.9534), ('QNG', 14.7702, 108.1219), ('GL', 13.8856, 108.4352), ('DL', 12.9123, 108.4301),
  ('KH', 12.0917, 108.9742), ('LD', 11.6615, 107.9804), ('DNI', 11.3396, 107.0708), ('TNI', 11.0637, 106.1696),
  ('HCM', 11.0273, 106.6615), ('DT', 10.5409, 105.9119), ('AG', 10.1846, 105.0394), ('VL', 9.9989, 106.2841),
  ('CT', 9.8047, 105.7536), ('CM', 9.1452, 105.1994))
SELECT r.id, r.name, r.province_code FROM regions r
WHERE r.province_code IS NOT NULL AND r.province_code NOT IN (SELECT code FROM p);

\echo '== 3. Nhieu khu vuc cung 1 tinh =='
SELECT province_code, count(*) AS so_khu_vuc, string_agg(name, ', ') AS ten
FROM regions WHERE province_code IS NOT NULL GROUP BY province_code HAVING count(*) > 1;

\echo '== 4. Diem thieu tinh / thieu ten VI / thieu anh / thieu cau chuyen =='
SELECT c.id, c.name, c.is_published,
       (c.region_id IS NULL OR r.province_code IS NULL) AS thieu_tinh,
       (coalesce(c.name_vi, '') = '') AS thieu_ten_vi,
       NOT EXISTS (SELECT 1 FROM checkpoint_images i WHERE i.checkpoint_id = c.id) AS thieu_anh,
       (coalesce(c.story_vi, '') = '' OR coalesce(c.story_en, '') = '') AS thieu_cau_chuyen
FROM checkpoints c LEFT JOIN regions r ON r.id = c.region_id
WHERE c.region_id IS NULL OR r.province_code IS NULL OR coalesce(c.name_vi, '') = ''
   OR NOT EXISTS (SELECT 1 FROM checkpoint_images i WHERE i.checkpoint_id = c.id)
   OR coalesce(c.story_vi, '') = '' OR coalesce(c.story_en, '') = ''
ORDER BY c.name;

\echo '== 5. Toa do ngoai khung VN hoac nghi dao lat-lng =='
SELECT id, name, latitude, longitude FROM checkpoints
WHERE latitude NOT BETWEEN 8 AND 24 OR longitude NOT BETWEEN 102 AND 118 OR latitude > longitude;

\echo '== 6. Diem cach tam tinh > 250 km =='
WITH p(code, lat, lng) AS (VALUES
  ('TQ', 22.4729, 105.1118), ('CB', 22.7357, 106.0702), ('LC', 22.3935, 103.1730), ('LCAI', 22.0583, 104.2982),
  ('TN', 22.0083, 105.8462), ('DB', 21.7895, 102.9658), ('LS', 21.8395, 106.6076), ('SL', 21.1876, 104.0877),
  ('PT', 21.0242, 105.2937), ('BN', 21.3179, 106.4324), ('QN', 21.2395, 107.2392), ('HN', 20.9896, 105.6963),
  ('HP', 20.8826, 106.4543), ('HY', 20.6243, 106.2639), ('NB', 20.3245, 106.0433), ('TH', 20.0494, 105.3308),
  ('NA', 19.2388, 104.9316), ('HT', 18.2882, 105.7232), ('QT', 17.2327, 106.5233), ('HUE', 16.3312, 107.5020),
  ('DN', 15.6528, 107.9534), ('QNG', 14.7702, 108.1219), ('GL', 13.8856, 108.4352), ('DL', 12.9123, 108.4301),
  ('KH', 12.0917, 108.9742), ('LD', 11.6615, 107.9804), ('DNI', 11.3396, 107.0708), ('TNI', 11.0637, 106.1696),
  ('HCM', 11.0273, 106.6615), ('DT', 10.5409, 105.9119), ('AG', 10.1846, 105.0394), ('VL', 9.9989, 106.2841),
  ('CT', 9.8047, 105.7536), ('CM', 9.1452, 105.1994)),
d AS (
  SELECT c.id, c.name, r.province_code,
         round((2 * 6371 * asin(sqrt(
           power(sin(radians((c.latitude - p.lat)::float8) / 2), 2) +
           cos(radians(p.lat::float8)) * cos(radians(c.latitude::float8)) *
           power(sin(radians((c.longitude - p.lng)::float8) / 2), 2))))::numeric) AS km
  FROM checkpoints c JOIN regions r ON r.id = c.region_id JOIN p ON p.code = r.province_code)
SELECT * FROM d WHERE km > 250 ORDER BY km DESC;

\echo '== 7. sort_order trung trong cung khu vuc =='
SELECT region_id, sort_order, count(*) AS so_diem, string_agg(name, ', ') AS ten
FROM checkpoints GROUP BY region_id, sort_order HAVING count(*) > 1 ORDER BY region_id, sort_order;

\echo '== Tong =='
SELECT (SELECT count(*) FROM regions) AS khu_vuc,
       (SELECT count(*) FROM regions WHERE province_code IS NOT NULL) AS khu_vuc_co_ma,
       (SELECT count(*) FROM checkpoints) AS diem,
       (SELECT count(*) FROM checkpoints WHERE is_published) AS diem_cong_khai;
