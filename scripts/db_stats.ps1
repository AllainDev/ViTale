$ErrorActionPreference = 'Stop'

docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT count(*) AS total, count(*) FILTER (WHERE char_length(answer) >= 800) AS long_ok, count(*) FILTER (WHERE char_length(answer) < 800) AS still_short, count(*) FILTER (WHERE char_length(answer) >= 1500) AS very_long FROM hanoi_knowledge;"

docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT count(DISTINCT topic) AS distinct_topics FROM hanoi_knowledge;"

docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT count(DISTINCT (topic, language)) AS topic_lang_pairs_with_data FROM hanoi_knowledge;"

docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT count(*) FILTER (WHERE language='vi') AS vi, count(*) FILTER (WHERE language='en') AS en FROM hanoi_knowledge;"
