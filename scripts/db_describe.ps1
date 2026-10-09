$ErrorActionPreference = 'Stop'
docker exec vitale_db psql -U postgres -d vitale_db -c "\d hanoi_knowledge"
