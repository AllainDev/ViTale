$ErrorActionPreference = 'Stop'

docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT topic, language, char_length(answer) AS chars FROM hanoi_knowledge WHERE char_length(answer) < 800 ORDER BY char_length(answer) LIMIT 30;"
