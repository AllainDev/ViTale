-- V3-19: read-only queries to cross-check /admin/reports/insights (last 30 days, UTC approx).
-- Run: docker exec -i vitale_db psql -U postgres -d vitale_db < scripts/report-crosscheck.sql

-- 1. Claim rate per batch (all time, revoked excluded) - compare with "Ti le kich hoat theo lo"
SELECT b.label, count(t.id) AS issued, count(t.claimed_at) AS claimed,
       round(count(t.claimed_at)::numeric / nullif(count(t.id), 0), 3) AS rate
FROM doll_token_batches b LEFT JOIN doll_tokens t ON t.batch_id = b.id AND t.revoked_at IS NULL
WHERE b.archived_at IS NULL GROUP BY b.id, b.label ORDER BY rate NULLS FIRST;

-- 2. Funnel: distinct sessions per event name
SELECT name, count(DISTINCT session_id) AS sessions FROM analytics_events
WHERE created_at >= now() - interval '30 days' GROUP BY name ORDER BY name;

-- 3. Rejected check-in reasons
SELECT props->>'reason' AS reason, count(*) FROM analytics_events
WHERE name = 'checkin_attempt' AND props->>'result' <> 'ok' AND created_at >= now() - interval '30 days'
GROUP BY 1 ORDER BY 2 DESC;

-- 4. Overdue requests: New, no status event, older than 24h
SELECT r.code, r.type, round(extract(epoch FROM now() - r.created_at) / 3600, 1) AS hours
FROM customer_requests r
WHERE r.status = 'New' AND r.created_at < now() - interval '24 hours'
  AND NOT EXISTS (SELECT 1 FROM customer_request_events e WHERE e.request_id = r.id AND e.kind = 'status')
ORDER BY r.created_at LIMIT 20;
