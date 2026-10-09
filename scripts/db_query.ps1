$ErrorActionPreference = 'Stop'

# Count and list
docker exec vitale_db psql -U postgres -d vitale_db -c 'SELECT COUNT(*) AS total FROM "HanoiKnowledges";'
docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT topic, language, COUNT(*) AS cnt FROM \"HanoiKnowledges\" GROUP BY topic, language ORDER BY topic, language LIMIT 50;"
