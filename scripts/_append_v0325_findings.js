// scripts/_append_v0325_findings.js — close entry for V-32.25
const fs = require('fs');
const path = require('path');

const entry = `

- **V-32.25 status**: ✅ CLOSED — commit b651f88. KB food Michelin Bib Gourmand complete (Hà Nội 2024+2025) 6 venues × vi+en = 12 rows. Sources tier 1: guide.michelin.com (official Michelin Guide), vietnamtourism.gov.vn (Cục Du lịch Quốc gia VN), vnexpress.net, eva.vn, flavorsofhanoi.com, tablejourney.com. Venues: Phở Gà Nguyệt (5B Phủ Doãn, Bib Gourmand 2023+2024+2025), Phở Khôi Hói (50 Hàng Vải, Bib Gourmand 2024+2025), Phở Bò Lâm (48 Hàng Vải, Bib Gourmand 2025 NEW), Mậu Dịch Số 37 (136G Trấn Vũ, Bib Gourmand 2025 NEW), Miến Lươn Chân Cầm (1 Chân Cầm, Bib Gourmand 2025 NEW), Ưu Đàm Chay (55 Nguyễn Du, Bib Gourmand 2025 NEW).

- **Plan v2 KB Food by Neighborhood — FULLY COMPLETE**: 8 commits (V-32.18 + V-32.19..V-32.25) = 45 venues × 2 langs = 90 food rows. Sources span tier 1 (Michelin Guide, BVHTTDL) + tier 2 (40+ Vietnamese food/travel sites). Backend image `vitale_api` serves all data via GetByTopicAsync + SearchAsync(MinRank=0.05).

- **Deferred Bib Gourmand entries (1-day coverage)**: Hibana by Koki, T.U.N.G Dining, Hà Thành Mansion (1-star/upscale), Sol Kitchen & Bar, Hanoi Garden, Lamai Garden, Mr Bảy Miền Tây, Luk Lak, Habakuk, Miến Lươn Đông Thịnh, Bún Chả Chan, 1946 Cửa Bắc, Chào Bạn, Tuyết Bún Chả 34, Phở Bò Ấu Triệu, The East, Xới Cơm — these can be added in a future session if needed (1 round ≈ 6 venues).

---

`;

const filePath = path.join(__dirname, '..', 'docs', 'v2', 'FINDINGS.md');
const existing = fs.readFileSync(filePath, 'utf8');
fs.writeFileSync(filePath, existing + entry, 'utf8');
console.log(`Appended ${entry.length} chars to FINDINGS.md (total now ${existing.length + entry.length} chars)`);