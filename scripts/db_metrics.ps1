$ErrorActionPreference = 'Stop'

$counts = docker exec vitale_db psql -U postgres -d vitale_db -tA -c "SELECT 'total=' || COUNT(*) FROM hanoi_knowledge"
$distinct = docker exec vitale_db psql -U postgres -d vitale_db -tA -c "SELECT 'distinct=' || COUNT(DISTINCT topic) FROM hanoi_knowledge"
$complete = docker exec vitale_db psql -U postgres -d vitale_db -tA -c "SELECT 'complete=' || COUNT(*) FROM (SELECT topic FROM hanoi_knowledge GROUP BY topic HAVING COUNT(*) = 4) t"
$partial = docker exec vitale_db psql -U postgres -d vitale_db -tA -c "SELECT 'partial=' || COUNT(*) FROM (SELECT topic FROM hanoi_knowledge GROUP BY topic HAVING COUNT(*) < 4) t"
$vi3plus = docker exec vitale_db psql -U postgres -d vitale_db -tA -c "SELECT 'vi_3plus=' || COUNT(*) FROM (SELECT topic FROM hanoi_knowledge WHERE language='vi' GROUP BY topic HAVING COUNT(*) > 2) t"

Write-Host "=== DB Metrics ==="
$counts
$distinct
$complete
$partial
$vi3plus

# Per language counts
docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT language, COUNT(*) AS total FROM hanoi_knowledge GROUP BY language ORDER BY language"
