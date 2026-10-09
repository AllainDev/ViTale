$ErrorActionPreference = 'Stop'

# Use docker exec with inline SQL via -c. Use single quotes around the SQL and double quotes inside.
$topics = @(
    'Hoan Kiem Lake',
    'Temple of Literature',
    'Ho Chi Minh Mausoleum',
    'Imperial Citadel of Thang Long',
    'One Pillar Pagoda',
    'Ly Thai To founding Thang Long 1010',
    "Nhà tù Hỏa Lò 'Hilton of Hanoi' history",
    '36 streets of Old Quarter',
    'Hanoi 36 phố phường 1000 years crafts',
    'Hàng Bông cotton street history',
    'Hàng Bạc silver street craft',
    'Hàng Mã funeral paper street',
    'Phố cổ Hà Nội architecture age',
    'Phố Pháp French Quarter Hanoi',
    'Tet Nguyen Dan Lunar New Year traditions',
    'Water puppetry múa rối nước',
    'Múa rối nước Thủy Cung village origin',
    'Hanoi calligraphers Tết streets',
    'Vietnamese street food etiquette'
)

# Build UNION ALL query
$unions = ''
foreach ($t in $topics) {
    $escaped = $t -replace "'", "''"
    if ($unions -ne '') { $unions += ' UNION ALL ' }
    $unions += "SELECT '$escaped' AS topic"
}
$sql = "WITH t(topic) AS ($unions) SELECT t.topic, COALESCE(SUM(CASE WHEN h.language='vi' THEN 1 ELSE 0 END),0) AS vi_count, COALESCE(SUM(CASE WHEN h.language='en' THEN 1 ELSE 0 END),0) AS en_count FROM t LEFT JOIN hanoi_knowledge h ON h.topic=t.topic GROUP BY t.topic ORDER BY t.topic;"

Write-Host "=== V-32.7 DB coverage ==="
docker exec vitale_db psql -U postgres -d vitale_db -c $sql
