$ErrorActionPreference = 'Stop'
docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT COUNT(*) AS total FROM hanoi_knowledge;"
Write-Host "---"
docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT topic, language, COUNT(*) AS cnt FROM hanoi_knowledge GROUP BY topic, language ORDER BY topic LIMIT 60;"
