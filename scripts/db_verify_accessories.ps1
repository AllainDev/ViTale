$ErrorActionPreference = 'Stop'

docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT topic, language, char_length(answer) AS chars FROM hanoi_knowledge WHERE topic LIKE '%Non la%' OR topic LIKE '%Ao dai Lemur%' OR topic LIKE '%Ruot tuong%' ORDER BY topic, language;"

Write-Host ""
Write-Host "=== Stats ==="
docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT count(*) FROM hanoi_knowledge WHERE source LIKE '%v32.7%';"
docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT count(*) FROM hanoi_knowledge;"
