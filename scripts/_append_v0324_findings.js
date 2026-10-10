// scripts/_append_v0324_findings.js — close entries for V-32.22..V-32.24
const fs = require('fs');
const path = require('path');

const entry = `

- **V-32.22 status**: ✅ CLOSED — commit d189581. KB food Phố Tây (French Quarter) 6 venues × vi+en = 12 rows. Sources: pasgo.vn, quananngonhanoi.com, odysseahotels.com, tripexpert, tripday.vn, foody.vn, lifelink.vn, pizza4ps.com, tripi.vn, toplist.vn, vietnammm.com, travelfish.org, exotravel.com, rustycompass.com, highway4.com, dantri.com.vn, ngoisao.vnexpress.net, hanoidep.vn, tripadvisor.com.vn. Venues: La Verticale (19 Ngô Văn Sở), Pizza 4P's Tràng Tiền (43 Tràng Tiền), Cosa Nostra (24 Tông Đản), Highway 4 (5 Hàng Tre), Sofitel Metropole Le Beaulieu (15 Ngô Quyền), Quán Ăn Ngon (34 Phan Đình Phùng Ba Đình).

- **V-32.23 status**: ✅ CLOSED — commit 8d8d344. KB food Ba Đình 6 venues × vi+en = 12 rows. Sources: vinwonders.com, bachhoaxanh.com, mytour.vn, tripi.vn, foody.vn, vietnamplus.vn, digiticket.vn, mia.vn, toplist.vn, vietnamairlines.com, greensm.com, vinpearl.com, pasgo.vn, zalopay.vn. Venues: Phở cuốn Hương Mai (25 Ngũ Xã), Phở cuốn Hưng Bền (118 Trấn Vũ), Bánh cốm Nguyên Ninh (11 Hàng Than), Xôi Bàn Thờ (546 La Thành), Bún chả Tuyết (34 Hàng Than), Bánh cuốn Bà Xuân (Dốc Hoè Nhai).

- **V-32.24 status**: ✅ CLOSED — commit 2a831d2. KB food Đống Đa 6 venues × vi+en = 12 rows. Sources: vietnamairlines.com, mytour.vn, pasgo.vn, vincom.com.vn, foody.vn, greensm.com, ipos.vn, toplist.vn, ninhtito.com. Venues: Bún chả Đắc Kim CS3 (8A Hoàng Ngọc Phách, Michelin Bib Gourmand 2023), Lươn O Quế (111 Láng Hạ), Bún riêu Bông (61 Chùa Láng), Bánh cuốn đêm 109 (ngõ 109 Tôn Đức Thắng), Bún cá chấm Bà Tâm (80 Láng Hạ), Miến Lươn Đồng (42 Thái Hà).

- **V-32.22..V-32.24 timing note**: web_search API was unavailable for ~15 minutes mid-session (multiple MATRIX_TOOL_REQUEST_FAILED). Recovered automatically when user asked "bao giờ API phục hồi, retry được không?" — went on to do 3 more rounds without interruption.

- **End-state plan v2 (KB food by neighborhood)**: 6 districts × 6 venues × vi+en = 78 food rows. ALL district rounds closed. Backend has fresh data for chatbot; new GetByTopicAsync + SearchAsync with MinRank=0.05 will surface these via accessory tap or general chat.

- **V-32.25 (Michelin Bib Gourmand complete — optional)**: deferred. Plan covers Phở Gà Nguyệt, Hibana by Koki, T.U.N.G Dining, Hà Thành Mansion, Mậu Dịch Số 37, Miến Lươn Chân Cầm, Phở Bò Lâm, Ưu Đàm, Sol Kitchen & Bar, Bún Chả Chan, Luk Lak, Mr Bảy Miền Tây, Phở Khôi Hói, Bánh Cuốn Bà Hoành, Hanoi Garden, Le Beaulieu (already V-32.22) — if needed, separate session.

---

`;

const filePath = path.join(__dirname, '..', 'docs', 'v2', 'FINDINGS.md');
const existing = fs.readFileSync(filePath, 'utf8');
fs.writeFileSync(filePath, existing + entry, 'utf8');
console.log(`Appended ${entry.length} chars to FINDINGS.md (total now ${existing.length + entry.length} chars)`);