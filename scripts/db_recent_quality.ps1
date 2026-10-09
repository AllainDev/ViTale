$ErrorActionPreference = 'Stop'
# Check the recent inserts - are they long like we expect?
docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT topic, language, char_length(answer) AS chars, array_length(string_to_array(answer, ' '), 1) AS words FROM hanoi_knowledge WHERE char_length(answer) >= 800 ORDER BY id DESC LIMIT 10;"
