$ErrorActionPreference = 'Stop'
docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT count(*) AS total, count(*) FILTER (WHERE char_length(answer) >= 800) AS long_entries, count(*) FILTER (WHERE char_length(answer) < 800) AS short_entries FROM hanoi_knowledge;"
