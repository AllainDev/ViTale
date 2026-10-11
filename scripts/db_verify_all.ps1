$ErrorActionPreference = 'Stop'
# Last inserted 10 rows
docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT topic, language, char_length(answer) AS chars FROM hanoi_knowledge ORDER BY created_at DESC LIMIT 10;"
