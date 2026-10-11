$ErrorActionPreference = 'Stop'
docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT count(*) AS short, count(*) FILTER (WHERE language='vi') AS vi_short, count(*) FILTER (WHERE language='en') AS en_short FROM hanoi_knowledge WHERE char_length(answer) < 800;"
