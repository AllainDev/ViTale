$ErrorActionFailure = 'SilentlyContinue'
$ErrorActionPreference = 'Stop'
# We search by English forms since DB topics are mainly English
docker exec vitale_db psql -U postgres -d vitale_db -c "SELECT DISTINCT topic FROM hanoi_knowledge WHERE topic ILIKE ANY (ARRAY['%ao dai%', '%non la%', '%conical hat%', '%traditional dress%', '%costume%', '%c%i luong%', '%accessories%', '%belt%', '%scarf%']) OR keywords ILIKE ANY (ARRAY['%ao dai%', '%non la%', '%conical%', '%trang phuc%', '%phu kien%']) LIMIT 30"
