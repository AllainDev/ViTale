/**
 * Hanoi stories — dữ liệu tham khảo cho Nàng Tấm kể chuyện.
 *
 * Mỗi truyện có:
 *   - id: định danh duy nhất
 *   - title.vi / title.en: tên truyện
 *   - summary.vi / summary.en: tóm tắt 1-2 câu
 *   - fullText.vi / fullText.en: bản kể chuyện đầy đủ (3-5 đoạn)
 *   - keywords: các từ khoá liên quan (để match với câu hỏi)
 *   - location: địa điểm gắn với truyện
 *   - duration: thời gian đọc/nghe ước tính
 *
 * Format TypeScript thuần — có thể import từ cả frontend (suggestion chip,
 * "Kể chuyện" UI) và backend (nạp vào system prompt qua JSON conversion).
 *
 * Nguồn tham khảo: truyền thuyết dân gian Hà Nội, tư liệu lịch sử phổ biến.
 * Tổng hợp tham khảo thêm từ TripAdvisor Hà Nội:
 *   https://www.tripadvisor.com.vn/Tourism-g293924-Hanoi-Vacations.html
 */

export type Language = 'vi' | 'en';

export interface LocalizedText {
  vi: string;
  en: string;
}

export interface HanoiStory {
  id: string;
  title: LocalizedText;
  /** Tóm tắt 1-2 câu, dùng cho suggestion chip hoặc tooltip */
  summary: LocalizedText;
  /** Bản kể chuyện đầy đủ (Nàng Tấm có thể dùng làm gợi ý narrative flow) */
  fullText: LocalizedText;
  /** Từ khoá để match với câu hỏi của user */
  keywords: string[];
  /** Địa điểm gắn với truyện (tên quận / phường / địa chỉ) */
  location: string;
  /** Thời gian kể chuyện ước tính (phút) */
  duration: number;
  /** Tags phụ: ['legend', 'history', 'culture', 'food-story', ...] */
  tags: string[];
}

export const HANOI_STORIES: HanoiStory[] = [
  {
    id: 'hoan-kiem-turtle-sword',
    title: {
      vi: 'Hồ Gươm — Gươm bàn trả thần rùa',
      en: 'Hoan Kiem Lake — The Returned Sword Legend',
    },
    summary: {
      vi: 'Vua Lê Lợi trả gươm thần cho rùa vàng dưới Hồ Gươm, khép lại 10 năm kháng chiến chống Minh.',
      en: 'King Lê Lợi returned the magical sword to the golden turtle in Hoan Kiem Lake, ending 10 years of resistance against the Ming.',
    },
    fullText: {
      vi:
        'Thuở nhà Lê sơ, sau khi đánh đuổi quân Minh, vua Lê Lợi cưỡi thuyền trên Hồ Tả Vọng. Bỗng một con rùa lớn nổi lên mặt nước. Vua rút gươm — thanh gươm thần Lê Lợi từng nhận từ đầm Lý Nhân — chỉ vào rùa. Rùa cõng gươm lặn xuống đáy hồ. Từ đó hồ được gọi là Hồ Gươm (Hồ Hoàn Kiếm — hồ "trả gươm"). Con rùa ấy sống rất lâu, đến đời Hồ Chí Minh vẫn thấy nó nổi lên. Năm 1968, xác rùa được phát hiện, hiện được lưu giữ tại đền Ngọc Sơn. Tương truyền rằng nếu rùa vàng xuất hiện, đó là điềm lành cho đất nước.',
      en:
        'In the early Lê dynasty, after driving out the Ming invaders, King Lê Lợi was boating on Tả Vọng Lake (now Hồ Gươm). A great turtle rose to the surface. The king drew his sword — the magical sword he had received from a fisherman in Lý Nhân swamp — and offered it to the turtle, which carried it down to the depths. The lake has been called Hoan Kiem ("Returned Sword") ever since. The turtle lived for a very long time — even Ho Chi Minh reportedly saw it surface. In 1968 its body was found and is now preserved at Ngoc Son Temple. Locals say the appearance of a giant turtle is a sign of peace for the nation.',
    },
    keywords: ['hoàn kiếm', 'hồ gươm', 'rùa', 'gươm', 'lê lợi', 'lê thái tổ', 'minh', 'ngọc sơn', 'hoan kiem', 'turtle', 'sword', 'legend'],
    location: 'Hồ Hoàn Kiếm, quận Hoàn Kiếm',
    duration: 3,
    tags: ['legend', 'history', 'must-know'],
  },
  {
    id: 'one-pillar-pagoda',
    title: {
      vi: 'Chùa Một Cột — Đóa sen ngàn năm',
      en: 'One Pillar Pagoda — The Thousand-Year Lotus',
    },
    summary: {
      vi: 'Vua Lý Thái Tông mơ thấy Phật trên đóa sen trong ao, bèn cho xây chùa trên cột đá giữa ao để tạ ơn.',
      en: 'King Lý Thái Tông dreamt of the Buddha on a lotus in a pond and built this temple on a single stone pillar to give thanks.',
    },
    fullText: {
      vi:
        'Năm 1049, vua Lý Thái Tông nằm mơ thấy Quan Âm Bồ Tát ngồi trên đóa sen trắng, dắt ông lên tòa sen vàng. Tỉnh dậy, vua kể chuyện với sư Thích Quảng Đức — một thiền sư lỗi lạc. Vua bèn sai đào ao hình vuông, xây cột đá giữa ao, dựng chùa trên cột. Chùa nhỏ bằng gỗ, rộng chừng 3m², có vì thành giống đóa sen, cột đá cao hơn 4m. Người đời gọi là Chùa Một Cót (Liên Hoa Tự). Trải qua nhiều lần trùng tu, chùa được xây lại bằng bê tông năm 1955, giữ nguyên hình dáng ban đầu. Truyền thuyết này tượng trưng cho sự thanh tịnh và lòng từ bi — Phật ngự trên đóa sen giữa đời thường, nhắc nhở con người giữ tâm trong sạch.',
      en:
        'In 1049, King Lý Thái Tông dreamed that the Goddess of Mercy (Quan Âm) sat on a white lotus and led him to a golden throne. Upon waking, he told the story to the venerable monk Thích Quảng Đức. The king ordered a square pond to be dug, a stone pillar erected in the middle, and a small temple built atop the pillar. The wooden temple, only about 3 m² wide, has a roof shaped like a lotus. It has been rebuilt in concrete in 1955 but kept its original form. The legend symbolizes purity and compassion — the Buddha seated on a lotus in everyday life, reminding humans to keep their hearts clean.',
    },
    keywords: ['một cột', 'chùa', 'lý thái tông', 'liên hoa', 'sen', 'quan âm', 'one pillar', 'pagoda', 'lotus'],
    location: 'Chùa Một Cột, phường Đội Cấn, quận Ba Đình',
    duration: 2,
    tags: ['legend', 'history', 'culture'],
  },
  {
    id: 'temple-of-literature',
    title: {
      vi: 'Văn Miếu — Trường đại học đầu tiên',
      en: 'Temple of Literature — Vietnam\'s First University',
    },
    summary: {
      vi: 'Năm 1076, Lý Nhân Tông lập Quốc Tử Giám trong khuôn viên Văn Miếu — trường đại học đầu tiên của Việt Nam, dành riêng cho con quan và hiền tài.',
      en: 'In 1076, King Lý Nhân Tông founded the Imperial Academy inside the Temple of Literature — Vietnam\'s first university, exclusively for noble children and scholars.',
    },
    fullText: {
      vi:
        'Năm 1070, vua Lý Thánh Tông cho xây Văn Miếu để thờ Khổng Tử và các bậc hiền triết. Sáu năm sau (1076), con trai ông là Lý Nhân Tông lập Quốc Tử Giám ngay trong khuôn viên — trường đại học đầu tiên của Việt Nam, dành cho con em quý tộc và những sĩ tử xuất sắc trong thi cử. Trường hoạt động suốt hơn 700 năm, đào tạo hàng nghìn tiến sĩ cho đất nước. Vào Văn Miếu, bạn sẽ thấy 82 bia Tiến sĩ (đời Lê - Mạc) — mỗi bia khắc tên những người đỗ đạt qua từng khoa thi. Các bia này được UNESCO công nhận Di sản Tư liệu Thế giới năm 2010. Trong sân có hồ nước "Thiên Quang Tỉnh Minh" tĩnh lặng — nghe tên thôi đã thấy tâm hồn thanh thoát. Hai hàng cây cổ thụ ôm lấy những mái ngói đỏ trầm mặc, như thời gian chậm lại ở đây.',
      en:
        'In 1070, King Lý Thánh Tông ordered the construction of the Temple of Literature (Văn Miếu) to honor Confucius and the sages. Six years later, his son Lý Nhân Tông founded the Imperial Academy (Quốc Tử Giám) on the grounds — Vietnam\'s first university, reserved for the children of nobles and outstanding scholars. The academy operated for over 700 years and produced thousands of graduates. Inside the temple you can see 82 stelae of doctoral graduates (Lê - Mạc dynasties) — each engraved with the names of successful candidates from each examination. The stelae were recognized by UNESCO as a Memory of the World in 2010. The courtyard has a serene pond called "Thiên Quang Tỉnh Minh" — even its name evokes clarity of mind. Two rows of ancient trees embrace the time-worn red-tiled roofs, as if time itself slows down here.',
    },
    keywords: ['văn miếu', 'quốc tử giám', 'khổng tử', 'lý nhân tông', 'lý thánh tông', 'tiến sĩ', 'temple of literature', 'confucius', 'university'],
    location: 'Văn Miếu - Quốc Tử Giám, phường Quốc Tử Giám, quận Đống Đa',
    duration: 4,
    tags: ['history', 'culture', 'unesco', 'must-know'],
  },
  {
    id: 'long-bien-bridge',
    title: {
      vi: 'Cầu Long Biên — Chứng nhân lịch sử',
      en: 'Long Bien Bridge — A Living Witness of History',
    },
    summary: {
      vi: 'Cây cầu sắt 110 năm tuổi do Pháp xây, từng bị bom Mỹ đánh sập 4 nhịp, vẫn là biểu tượng kiên cường của Hà Nội.',
      en: 'A 110-year-old iron bridge built by the French, bombed 4 times by the US, still stands as a symbol of Hanoi\'s resilience.',
    },
    fullText: {
      vi:
        'Khởi công năm 1899, hoàn thành năm 1902, Cầu Long Biên là cây cầu sắt đầu tiên bắc qua sông Hồng, do kỹ sư Daydé & Pillé (Pháp) thiết kế dưới sự chỉ đạo của Toàn quyền Đông Dương Paul Doumer. Cầu dài 1.680m, gồm 19 nhịp, ban đầu chỉ dành cho đường sắt, sau thêm làn cho xe ngựa và người đi bộ. Trong chiến tranh, cầu bị không quân Mỹ ném bom 4 lần, 4 nhịp cầu và 2 trụ bị sập, nhưng phần còn lại vẫn đứng vững như chứng tích. Sau giải phóng, cầu tiếp tục được sửa chữa, mở cổng cho tàu hoả và xe máy. Đến nay, dù đã có nhiều cầu mới hiện đại hơn, người Hà Nội vẫn yêu quý cầu Long Biên. Buổi sáng sớm, các cụ già tập dưỡng sinh, các bạn trẻ chụp ảnh "sống ảo" bên cầu — mỗi người một kiểu, nhưng ai cũng thấy cây cầu này là một phần ký ức không thể thiếu của Hà Nội.',
      en:
        'Construction began in 1899 and was completed in 1902. Long Bien Bridge was the first iron bridge across the Red River, designed by French engineers Daydé & Pillé under the direction of Governor-General Paul Doumer. The bridge spans 1,680 m across 19 spans, originally for trains only, later adding lanes for carriages and pedestrians. During the war, US bombers struck it four times, collapsing 4 spans and 2 piers, yet the rest held firm like a witness to history. After liberation, the bridge was repaired and reopened for trains and motorbikes. Today, despite many newer bridges, Hanoians still love Long Bien. In the early morning, elders practice tai chi, while young people come for photos — everyone agrees this bridge is part of Hanoi\'s inseparable memory.',
    },
    keywords: ['cầu long biên', 'sông hồng', 'pháp', 'doumer', 'lịch sử', 'long bien bridge', 'red river', 'french', 'history'],
    location: 'Cầu Long Biên, nối quận Hoàn Kiếm và quận Long Biên',
    duration: 3,
    tags: ['history', 'architecture', 'must-know'],
  },
  {
    id: 'old-quarter-36-streets',
    title: {
      vi: '36 phố phường — Bản đồ của nghề',
      en: '36 Streets of the Old Quarter — A Map of Trades',
    },
    summary: {
      vi: 'Mỗi phố mang tên một nghề thủ công truyền thống, từ Hàng Bạc, Hàng Đồng đến Hàng Mành — tấm bản đồ sống của thương mại Hà Nội xưa.',
      en: 'Each street bears the name of a traditional craft — from Hàng Bạc (Silver), Hàng Đồng (Copper) to Hàng Mành — a living map of old Hanoi\'s commerce.',
    },
    fullText: {
      vi:
        'Phố cổ Hà Nội ngày nay có 36 phố, hình thành từ thế kỷ 11 quanh hoàng thành Thăng Long. Theo thời gian, mỗi phố chuyên một nghề — người thợ sống tập trung trên cùng một con phố để dễ bảo trợ lẫn nhau. Đó là lý do tên phố bắt đầu bằng "Hàng" (hàng hoá): Hàng Bạc (đồ bạc), Hàng Đồng (đồ đồng), Hàng Thiếc (đồ thiếc), Hàng Mành (vải mành), Hàng Vải (vải vóc), Hàng Lụa (lụa), v.v. Thú vị là mỗi phố còn có một "vị thần hộ mệnh" — tục lệ thờ Thành Hoàng làng, giúp bảo vệ dân phố. Ngày nay, nhiều phố đã đổi nghề, nhưng tên vẫn giữ, trở thành bản đồ sống cho khách tham quan muốn khám phá lịch sử thương mại Hà Nội. Đi bộ vòng quanh phố cổ vào sáng sớm, bạn sẽ ngửi thấy mùi bánh mì nướng, nghe tiếng rao của bà cụ bán rau, thấy những ngôi nhà ống cổ kín với cửa gỗ chạm trổ — như bước vào bức tranh sơn mài sống động về Hà Nội xưa.',
      en:
        'Hanoi\'s Old Quarter has 36 streets, formed around the Thăng Long citadel from the 11th century. Over time, each street specialized in a craft — artisans clustering together for mutual support. That\'s why the names start with "Hàng" (goods): Hàng Bạc (Silver), Hàng Đồng (Copper), Hàng Thiếc (Tin), Hàng Mành (Hemp cloth), Hàng Vải (Fabric), Hàng Lụa (Silk), and so on. Interestingly, each street also has a guardian spirit — a tradition of worshipping the village\'s Thành Hoàng to protect the locals. Today, many streets have changed trades but kept their names, becoming a living map for visitors exploring Hanoi\'s commercial history. Walking through the Old Quarter in the early morning, you can smell baking bread, hear the call of an old woman selling vegetables, see ancient tube houses with carved wooden doors — like stepping into a vivid lacquer painting of old Hanoi.',
    },
    keywords: ['phố cổ', '36 phố phường', 'hàng bạc', 'hàng đồng', 'hàng mành', 'old quarter', 'streets', 'crafts'],
    location: 'Quận Hoàn Kiếm',
    duration: 5,
    tags: ['culture', 'history', 'walk'],
  },
  {
    id: 'pho-origin',
    title: {
      vi: 'Phở Hà Nội — Từ Nam Định lên phố cổ',
      en: 'Hanoi Pho — From Nam Dinh to the Old Quarter',
    },
    summary: {
      vi: 'Món phở xuất phát từ làng Vân Cù (Nam Định) đầu thế kỷ 20, được bà cụ Cồ mang lên Hà Nội bán ở phố cổ và trở thành biểu tượng ẩm thực thủ đô.',
      en: 'Pho originated in Vân Cù village (Nam Dinh) in the early 20th century, brought to Hanoi by Mrs. Cồ and sold in the Old Quarter, becoming the capital\'s culinary icon.',
    },
    fullText: {
      vi:
        'Câu chuyện về phở Hà Nội bắt đầu từ làng Vân Cù, huyện Ý Yên, tỉnh Nam Định — nơi sinh ra món phở bò đầu tiên của Việt Nam vào khoảng 1900-1910. Vợ chồng bà Nguyễn Thị Cồ và ông Vũ Hữu Đường chuyên bán phở ở chợ Vân Cù. Khoảng 1910-1920, gia đình bà Cồ di cư lên Hà Nội, mở quán phở đầu tiên trên phố Bát Đàn — nay là phố Hàng Bông. Phở bà Cồ nổi tiếng vì nước dùng trong vắt, ngọt từ xương bò ninh kỹ với gừng nướng, hành nướng, quế, hồi, thảo quả. Bánh phở tươi mềm, thịt bò chín tái hoặc chín, hành lá, rau thơm. Khác với phở Nam Định (nước dùng đậm, ngọt), phở Hà Nội thanh hơn, hương vị tinh tế — phù hợp với khí hậu se lạnh miền Bắc. Sau này, các hiệu phở gia truyền nổi tiếng ra đời: Phở Thìn (Lãn Ông), Phở Bát Đàn, Phở Gia Truyền (Bát Đàn), Phở Thúy (Ngo Hàng Bông). Mỗi hiệu có bí quyết riêng — công thức nước dùng, kiểu thái thịt, nhiệt độ bát phở — nhưng tựu trung đều giữ tinh thần "phở Hà Nội": nước trong, ngọt thanh, thịt mềm, ăn nóng với tương đen và chanh.',
      en:
        'The story of Hanoi pho begins in Vân Cù village, Ý Yên district, Nam Dinh province — where Vietnam\'s first beef pho was born around 1900-1910. Mrs. Nguyễn Thị Cồ and her husband Vũ Hữu Đường sold pho at Vân Cù market. Around 1910-1920, the family moved to Hanoi, opening the first pho shop on Bát Đàn street (now Hàng Bông). Mrs. Cồ\'s pho was famous for its clear, sweet broth — simmered long from beef bones with roasted ginger, roasted shallots, cinnamon, star anise, and cardamom. Fresh soft noodles, rare or well-done beef, scallions, and herbs. Different from Nam Dinh pho (richer and sweeter), Hanoi pho is lighter and more refined, suiting the cooler northern climate. Later, famous family-run shops emerged: Phở Thìn (Lãn Ông), Phở Bát Đàn, Phở Gia Truyền (Bát Đàn), Phở Thúy (Ngo Hàng Bông). Each has its own secrets — broth recipe, meat-cutting style, bowl temperature — but all keep the spirit of "Hanoi pho": clear broth, light sweetness, tender meat, eaten hot with dark soy and lime.',
    },
    keywords: ['phở', 'pho', 'bát đàn', 'hàng bông', 'nam định', 'vân cù', 'bà cồ', 'phở thìn', 'lãn ông'],
    location: 'Phố Bát Đàn (Hàng Bông) — quận Hoàn Kiếm',
    duration: 3,
    tags: ['food-story', 'history', 'must-know'],
  },
  {
    id: 'eggs-of-lake-west',
    title: {
      vi: 'Cà phê trứng — Ly cà phê 70 năm tuốn ven Hồ Tây',
      en: 'Egg Coffee — 70 Years by West Lake',
    },
    summary: {
      vi: 'Ông Nguyễn Văn Giản sáng chế cà phê trứng từ năm 1946 khi sữa khan hiếm, dùng lòng đỏ trứng đánh bông tạo vị béo — món signature của Hà Nội.',
      en: 'Mr. Nguyễn Văn Giản invented egg coffee in 1946 when milk was scarce, using whipped egg yolks for creaminess — now Hanoi\'s signature drink.',
    },
    fullText: {
      vi:
        'Sau Cách mạng Tháng Tám 1945, sữa tươi trở nên khan hiếm ở Hà Nội. Ông Nguyễn Văn Giản, chủ một quán cà phê nhỏ trên phố Nguyễn Hữu Huân, đã nghĩ ra cách thay thế: dùng lòng đỏ trứng gà đánh bông với đường và một chút sữa đặc, hấp cách thuỷ cho tới khi hỗn hợp đặc quánh như kem. Rót hỗn hợp này lên đáy cốc, sau đó rót cà phê đen nóng chậm rãi qua phễu — người uống tự khuấy đều, lớp kem trứng từ từ hoà vào cà phê tạo vị ngọt béo, thơm nồng. Quán cà phê Giảng nằm trong ngõ nhỏ cạnh Hồ Gươm, nổi tiếng với giới văn nghệ sĩ Hà Nội. Sau này, nhiều quán khác cũng phục vụ cà phê trứng theo công thức tương tự — nhưng công thức gốc vẫn là của ông Giản. Cà phê trứng trở thành một "signature" của Hà Nội, đặc biệt phù hợp với mùa đông lạnh — ly cà phê nóng bốc khói với lớp kem mịn màng, vừa thổi vừa nhấp, đủ sưởi ấm cả tay lẫn lòng.',
      en:
        'After the August Revolution of 1945, fresh milk became scarce in Hanoi. Mr. Nguyễn Văn Giản, owner of a small café on Nguyễn Hữu Huân street, found a substitute: whipping egg yolks with sugar and a touch of condensed milk, then steaming the mixture until it thickened like custard. This cream was poured at the bottom of the cup, and hot black coffee was slowly dripped on top. The drinker stirs to blend, the egg cream slowly melding with the coffee to create a sweet, velvety, aromatic drink. The Giảng café, tucked in a small alley near Hoan Kiem Lake, was a favorite haunt of Hanoi\'s artists. Later, many cafés served egg coffee with similar recipes, but the original remains Mr. Giản\'s. Egg coffee became a Hanoi signature, especially suited to cold winter days — a steaming cup with a velvety top, sipped slowly, warming both hands and heart.',
    },
    keywords: ['cà phê trứng', 'giảng', 'nguyễn văn giản', 'hồ tây', 'nguyễn hữu huân', '1946', 'egg coffee', 'giang'],
    location: '39 Nguyễn Hữu Huân (quán Giảng), quận Hoàn Kiếm',
    duration: 2,
    tags: ['food-story', 'history', 'must-know'],
  },
];

// ── Helper: tìm truyện theo keyword ──────────────────────────────
export function findStoriesByKeyword(keyword: string, limit = 3): HanoiStory[] {
  const kw = keyword.toLowerCase().trim();
  if (!kw) return [];
  const scored = HANOI_STORIES.map((s) => {
    const score =
      s.keywords.reduce((acc, k) => (k.toLowerCase().includes(kw) || kw.includes(k.toLowerCase()) ? acc + 1 : acc), 0) +
      (s.title.vi.toLowerCase().includes(kw) ? 2 : 0) +
      (s.title.en.toLowerCase().includes(kw) ? 2 : 0) +
      (s.location.toLowerCase().includes(kw) ? 1 : 0);
    return { story: s, score };
  })
    .filter((x) => x.score > 0)
    .sort((a, b) => b.score - a.score)
    .slice(0, limit);
  return scored.map((x) => x.story);
}

// ── Helper: random story (cho "kể chuyện bất kỳ") ──────────────
export function getRandomStory(): HanoiStory {
  return HANOI_STORIES[Math.floor(Math.random() * HANOI_STORIES.length)];
}
