// scripts/_append_v0328_findings.js — close entries for V-32.26..V-32.28
const fs = require('fs');
const path = require('path');

const entry = `

- **V-32.26 status**: ✅ CLOSED — commit 7d93a5d. Michelin deferred round 1: 6 venues × vi+en = 12 rows. Sources tier 1: guide.michelin.com, vietnamtourism.gov.vn. Venues: Hibana by Koki (11 Lê Phụng Hiểu, 1 Michelin Star), T.U.N.G Dining (2C Quang Trung, Selected), Hà Thành Mansion (14 Ngô Văn Sở, 1 Star 2025 NEW), Luk Lak (4A Lê Thánh Tông, Bib Gourmand), Mr Bảy Miền Tây (79 Hàng Dầu, Bib Gourmand), Habakuk (Alley 4 Phan Huy Chú, Bib Gourmand).

- **V-32.27 status**: ✅ CLOSED — commit 9789843. Michelin deferred round 2: 6 venues × vi+en = 12 rows. Sources tier 1: guide.michelin.com, vietnamtourism.gov.vn. Venues: Bún Chả Chan (114 Mai Hắc Đế, Bib Gourmand), Miến Lươn Đông Thịnh (87 Hàng Dầu, Bib Gourmand 40+ years), Phở Bò Ấu Triệu (34 Ấu Triệu, Bib Gourmand), 1946 Cửa Bắc (3 ngõ Yên Thành/61 Cửa Bắc, Bib Gourmand), Xới Cơm (107 ngõ 36 Láng Hạ, Bib Gourmand), The East (5B Tông Duy Tân, Selected).

- **V-32.28 status**: ✅ CLOSED — commit 7404bc3. Michelin deferred round 3 (final): 6 venues × vi+en = 12 rows. Sources tier 1: guide.michelin.com, vietnamtourism.gov.vn, autourasia.com. Venues: Hanoi Garden (36 Hàng Mành, Selected), Lamai Garden (36B Đê Quai, 1 Star + Green Star 2025), Chào Bạn (98 Tô Ngọc Vân, Bib Gourmand), Bánh Cuốn Bà Hoành (66 Tô Hiến Thành, Bib Gourmand), Phở Gà Châm (64-68 Yên Ninh, Selected), Vien Dining (3 ngõ Bà Triệu, Selected).

- **Plan v2 KB Food by Neighborhood — FULLY COMPLETE**: 11 commits (V-32.18 + V-32.19..V-32.28) = 63 venues × 2 langs = 126 food rows. Coverage spans 6 Hà Nội districts + 22 Michelin Bib Gourmand venues + 9 Michelin 1-Star/Selected/Green Star venues. Backend serves all via GetByTopicAsync + SearchAsync(MinRank=0.05).

- **Sources used (cumulative)**: tier 1 (Michelin Guide, BVHTTDL) + tier 2 (40+ Vietnamese food/travel sites including vietnammm.com, mia.vn, greensm.com, vinwonders.com, vietnamairlines.com, tripi.vn, bachhoaxanh.com, toplist.vn, bloganchoi.com, hanoireview.vn, arrivalguides.com, mytour.vn, triptap.com, buulong.com.vn, vincom.com.vn, foody.vn, ipos.vn, ninhtito.com, pasgo.vn, quananngonhanoi.com, odysseahotels.com, tripexpert, tripday.vn, lifelink.vn, pizza4ps.com, travelfish.org, exotravel.com, rustycompass.com, highway4.com, dantri.com.vn, ngoisao.vnexpress.net, hanoidep.vn, tripadvisor.com.vn, digiticket.vn, vietnamplus.vn, vinpearl.com, zalopay.vn, eva.vn, flavorsofhanoi.com, tablejourney.com, autourasia.com, vnexpress.net, emdoi.vn, mapstr.com).

---

`;

const filePath = path.join(__dirname, '..', 'docs', 'v2', 'FINDINGS.md');
const existing = fs.readFileSync(filePath, 'utf8');
fs.writeFileSync(filePath, existing + entry, 'utf8');
console.log(`Appended ${entry.length} chars to FINDINGS.md (total now ${existing.length + entry.length} chars)`);