$ErrorActionPreference = 'Stop'

# Look for our 3 topics (use bytea/text with right encoding)
$sql = 'SELECT id, topic, language, char_length(answer) AS chars FROM hanoi_knowledge WHERE char_length(answer) > 500 AND (topic LIKE ''%Non la%'' OR topic LIKE ''%conical%'' OR topic LIKE ''%Lemur%'' OR topic LIKE ''%tượng%'') ORDER BY topic, language;'

docker exec vitale_db psql -U postgres -d vitale_db -c $sql
