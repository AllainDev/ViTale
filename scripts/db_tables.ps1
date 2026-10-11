$ErrorActionPreference = 'Stop'

docker exec vitale_db psql -U postgres -d vitale_db -c "\dt"
Write-Host "---"
docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT tablename FROM pg_tables WHERE schemaname='public';"
