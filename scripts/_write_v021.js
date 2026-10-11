// scripts/_write_v021.js
// V-32.21 — Tây Hồ district: 6 venues × vi+en = 12 rows
const fs = require('fs');
const path = require('path');

const venues = [
  {
    vi: {
      topic: 'Bánh tôm Hồ Tây 1 Thanh Niên Tây Hồ',
      question: 'Kể về nhà hàng Bánh tôm Hồ Tây ở 1 Thanh Niên, phường Yên Phụ, quận Tây Hồ: lịch sử từ 1930-1940, công thức tôm Hồ Tây bọc bột chiên giòn, view chùa Trấn Quốc, và vị trí biểu tượng trên đường Thanh Niên.',
      answer:
        'Nhà hàng Bánh tôm Hồ Tây tại số 1 đường Thanh Niên, phường Yên Phụ, quận Tây Hồ là địa chỉ biểu tượng nhất của món bánh tôm Hà Nội, nằm ở vị trí đắc địa nơi đường Thanh Niên chạy giữa Hồ Tây và Hồ Trúc Bạch, đối diện chùa Trấn Quốc linh thiêng. Bánh tôm Hồ Tây được cho là đã xuất hiện từ những năm 1930-1940 của thế kỷ XX, khởi nguồn từ các gánh hàng rong ven hồ với nguyên liệu chính là tôm nước ngọt đánh bắt trực tiếp từ Hồ Tây — loại tôm rảo, tôm càng xanh vỏ mỏng, thịt chắc ngọt. Công thức truyền thống: tôm tươi bọc lớp bột pha trộn giữa bột mì và bột năng với trứng vịt, rồi cho vào chảo ngập mỡ nóng già rán chín tới, vỏ vàng giòn rụm, nhân tôm ngọt đậm. Ngày nay lượng tôm Hồ Tây giảm nên quán chuyển sang dùng tôm đồng tươi thịt chắc nhưng vẫn giữ công thức. Mỗi suất 3 chiếc giá khoảng 80.000-130.000 VND, ăn kèm rau sống và nước mắm chua ngọt. Không gian quán rộng, có khu ngoài trời hướng thẳng ra mặt hồ, ngồi chiều mát ngắm chùa Trấn Quốc phía bên kia mặt nước. Giờ mở cửa 09:00-21:00 hằng ngày, quán phục vụ cả khách Việt lẫn khách quốc tế và đã trở thành điểm dừng chân kinh điển của tour ẩm thực Hà Nội.',
      keywords: 'bánh tôm hồ tây, bánh tôm thanh niên, nhà hàng bánh tôm hồ tây, west lake shrimp cake, shrimp cake hanoi, banh tom ho tay, hồ tây, đường thanh niên, chùa trấn quốc, quán view hồ tây, ăn gì ở tây hồ',
      sources:
        'https://vietnammm.com/banh-tom-ho-tay/,https://mia.vn/cam-nang-du-lich/banh-tom-ho-tay-thuong-thuc-net-dep-cua-am-thuc-ha-noi-2818,https://hanoidep.vn/banh-tom-ho-tay/,https://vinwonders.com/vi/wonderpedia/news/banh-tom-ho-tay-ha-noi/'
    },
    en: {
      topic: 'Bánh tôm Hồ Tây 1 Thanh Niên Tây Hồ',
      question: 'Tell me about the iconic Bánh tôm Hồ Tây restaurant at 1 Thanh Niên Street, Yên Phụ Ward, Tây Hồ District: 1930s-1940s origin, West Lake freshwater shrimp battered and deep-fried, view of Trấn Quốc Pagoda, and its landmark location on Thanh Niên Street.',
      answer:
        'Bánh tôm Hồ Tây restaurant at 1 Thanh Niên Street, Yên Phụ Ward, Tây Hồ District is the most iconic address for Hà Nội shrimp cakes, occupying a prime spot where Thanh Niên road runs between West Lake (Hồ Tây) and Trúc Bạch Lake, directly facing Trấn Quốc Pagoda. The dish is believed to have emerged in the 1930s-1940s as street food sold by roaming vendors along West Lake shores, with the signature ingredient being freshwater shrimp — tôm rảo or tôm càng xanh — caught directly from the lake, prized for thin shells and naturally sweet firm flesh. Traditional preparation: fresh shrimp dipped in a batter of wheat flour, tapioca starch and duck egg, then deep-fried in hot oil until the shell turns golden and shatteringly crisp while the shrimp inside stays juicy. With West Lake shrimp stocks declining, the restaurant now sources freshwater shrimp from surrounding farms but preserves the original recipe. A standard portion of 3 pieces costs 80,000-130,000 VND, served with fresh herbs and a sweet-sour fish sauce dip. The dining room is spacious with an outdoor terrace facing straight onto the lake, perfect for cool afternoons watching boats glide past Trấn Quốc Pagoda on the opposite shore. Open daily 09:00-21:00, the restaurant welcomes both Vietnamese diners and international travelers and is the quintessential stop on any Hà Nội food tour.',
      keywords: 'bánh tôm hồ tây, west lake shrimp cake, shrimp cake hanoi, banh tom ho tay, hanoi street food, thanh niên street, trấn quốc pagoda, west lake restaurants, tay ho district food, hanoi must try',
      sources:
        'https://vietnammm.com/banh-tom-ho-tay/,https://mia.vn/cam-nang-du-lich/banh-tom-ho-tay-thuong-thuc-net-dep-cua-am-thuc-ha-noi-2818,https://hanoidep.vn/banh-tom-ho-tay/,https://vinwonders.com/vi/wonderpedia/news/banh-tom-ho-tay-ha-noi/'
    }
  },
  {
    vi: {
      topic: 'Bánh tôm Hoà Nhã 49 Đặng Thai Mai Tây Hồ',
      question: 'Kể về Bánh tôm Hoà Nhã ở 49 ngõ 50 Đặng Thai Mai, phường Quảng An, quận Tây Hồ: vị trí ngay cổng Phủ Tây Hồ, công thức gia truyền ba miền tôm bọc bột chiên giòn, giá bình dân, và văn hóa xếp hàng cuối tuần.',
      answer:
        'Bánh tôm Hoà Nhã tọa lạc tại số 49 ngõ 50 Đặng Thai Mai (tức số 49 phố Phủ Tây Hồ), phường Quảng An, quận Tây Hồ, là một trong những quán bánh tôm lâu đời và đông khách nhất khu vực Phủ Tây Hồ. Quán nằm ngay cổng vào Phủ Tây Hồ — ngôi đền thờ vua Lý Thái Tổ thu hút rất đông du khách và người dân đi lễ đầu năm — nên lượng khách ghé ăn sau khi thăm Phủ hoặc đi dạo Hồ Tây tăng đột biến vào dịp Tết, rằm và cuối tuần. Công thức gia truyền: tôm tươi (ngày nay phần lớn là tôm đồng hoặc tôm sú nuôi) bọc bột mì trộn trứng, chiên trong chảo mỡ ngập, vỏ giòn rụm vàng ươm, nhân tôm chắc ngọt. Suất 3 chiếc khoảng 60.000 VND, ăn kèm rau sống, dưa leo, nước mắm chua ngọt pha tỏi ớt. Quán có không gian bình dân, bàn ghế nhựa kê vỉa hè và trong nhà, giờ mở cửa 08:00-21:00 hằng ngày. Bánh tôm Hoà Nhã thường được các trang ẩm thực lớn như vietnamairlines.com, mia.vn, greensm.com xếp vào top quán bánh tôm ngon nhất Hồ Tây, là địa chỉ thân thuộc của cư dân quận Tây Hồ và du khách nước ngoài muốn trải nghiệm món ăn đường phố Hà Nội đúng điệu.',
      keywords: 'bánh tôm hoà nhã, bánh tôm phủ tây hồ, hoà nhã 49 đặng thai mai, quán bánh tôm tây hồ, west lake shrimp cake shop, banh tom phu tay ho, hanoi shrimp cake street food, hồ tây ăn gì',
      sources:
        'https://www.vietnamairlines.com/cn/vi/plan-book/travel/travel-guide/banh-tom-ho-tay,https://mia.vn/cam-nang-du-lich/banh-tom-ho-tay-thuong-thuc-net-dep-cua-am-thuc-ha-noi-2818,https://www.greensm.com/vn-vi/news/banh-tom-ho-tay-ha-noi'
    },
    en: {
      topic: 'Bánh tôm Hoà Nhã 49 Đặng Thai Mai Tây Hồ',
      question: 'Tell me about Bánh tôm Hoà Nhã at 49 Ngõ 50 Đặng Thai Mai (49 Phủ Tây Hồ), Quảng An Ward, Tây Hồ District: location right at Phủ Tây Hồ gate, family-recipe battered deep-fried shrimp, affordable pricing, and weekend queue culture.',
      answer:
        'Bánh tôm Hoà Nhã sits at 49 Ngõ 50 Đặng Thai Mai (also addressed as 49 Phủ Tây Hồ), Quảng An Ward, Tây Hồ District, and is among the oldest and most-frequented shrimp-cake vendors in the Phủ Tây Hồ cluster. The shop stands literally at the gate of Phủ Tây Hồ — the historic temple dedicated to King Lý Thái Tổ — which draws heavy pilgrim and tourist traffic, especially during Tết, rằm and weekends, so queues build quickly after morning temple visits and West Lake walks. Family-recipe preparation: fresh shrimp (now mostly river shrimp or farmed black tiger shrimp, since native lake stocks have declined) dipped in wheat-flour batter with egg, then deep-fried in a vat of hot oil until the shell becomes shatteringly crisp and golden while the shrimp inside stays firm and sweet. A portion of 3 cakes runs about 60,000 VND, served with fresh herbs, cucumber and a sweet-sour fish sauce dip with garlic and chili. The setting is unpretentious — plastic stools partly on the sidewalk, partly indoors — open daily 08:00-21:00. Major Vietnamese food publications including vietnamairlines.com, mia.vn and greensm.com regularly place Hoà Nhã in their top shrimp-cake lists for the West Lake area, making it a familiar haunt for Tây Hồ residents and the go-to address for foreign visitors who want the authentic Hà Nội street-food experience.',
      keywords: 'banh tom hoa nha, phu tay ho shrimp cake, hoa nha 49 dang thai mai, west lake shrimp cake, hanoi shrimp cake shop, tay ho district food, hanoi street food must try, banh tom phu tay ho',
      sources:
        'https://www.vietnamairlines.com/cn/vi/plan-book/travel/travel-guide/banh-tom-ho-tay,https://mia.vn/cam-nang-du-lich/banh-tom-ho-tay-thuong-thuc-net-dep-cua-am-thuc-ha-noi-2818,https://www.greensm.com/vn-vi/news/banh-tom-ho-tay-ha-noi'
    }
  },
  {
    vi: {
      topic: 'Chả cá Hồ Tây 1 Nguyễn Đình Thi Tây Hồ',
      question: 'Kể về nhà hàng Chả cá Hồ Tây ở 1 Nguyễn Đình Thi, quận Tây Hồ: hệ thống chả cá lớn view hồ, công thức phi-lê cá lăng ướp nghệ riềng, chảo gang nướng tại bàn, không gian rộng cho gia đình.',
      answer:
        'Chả cá Hồ Tây là hệ thống nhà hàng chả cá nổi tiếng với cơ sở gốc tại số 1 Nguyễn Đình Thi, phường Quảng An, quận Tây Hồ, trên con đường chạy vòng quanh bán đảo Ngũ Xã và Hồ Tây. Khác với Chả cá Lã Vọng gốc ở 14 Chả Cá (Hoàn Kiếm) khai trương từ năm 1906 bởi gia tộc họ Đoàn, Chả cá Hồ Tây ra đời muộn hơn nhưng kế thừa công thức truyền thống: phi-lê cá lăng (hoặc cá quả, cá nheo) ướp nước riềng, nghệ, mẻ, hạt tiêu, nước mắm rồi kẹp vào cặp tre nướng trên lò than, khi dọn ra bàn cho vào chảo gang nóng dầu ăn để khách tự nướng lại tại bàn. Cách ăn chuẩn: gắp miếng chả ra bát, bẻ bún rối, rau thì là, hành lá, húng láng, lạc rang, chấm mắm tôm pha ớt chanh. Điểm đặc biệt của cơ sở Tây Hồ là không gian rộng rãi, nhiều tầng, view nhìn ra Hồ Tây và hồ Trúc Bạch, phù hợp nhóm bạn đông người và gia đình có trẻ nhỏ. Giá tham khảo 120.000-200.000 VND/người. Hệ thống hiện có nhiều chi nhánh trên đường Nguyễn Đình Thi và các quận khác, nhưng cơ sở 1 Nguyễn Đình Thi vẫn được xem là địa chỉ tham chiếu của thương hiệu.',
      keywords: 'chả cá hồ tây, chả cá nguyễn đình thi, chả cá tây hồ, cha ca ho tay, west lake grilled fish, hanoi turmeric fish, chả cá lã vọng biến thể, nhà hàng view hồ tây, ăn gì ở ngũ xã',
      sources:
        'https://buulong.com.vn/nha-hang-cha-ca-ngon-ha-noi.html,https://vinwonders.com/vi/wonderpedia/news/banh-tom-ho-tay-ha-noi/'
    },
    en: {
      topic: 'Chả cá Hồ Tây 1 Nguyễn Đình Thi Tây Hồ',
      question: 'Tell me about Chả cá Hồ Tây restaurant at 1 Nguyễn Đình Thi, Tây Hồ District: large chain with lake view, traditional catfish fillet marinated in turmeric-galangal, charcoal grill at the table, spacious setting for families.',
      answer:
        'Chả cá Hồ Tây is a well-known grilled-fish restaurant chain whose flagship sits at 1 Nguyễn Đình Thi, Quảng An Ward, Tây Hồ District, on the road that loops around the Ngũ Xã peninsula and West Lake. Unlike the original Chả cá Lã Vọng at 14 Chả Cá Street (Hoàn Kiếm District) which has operated since 1906 under the Đoàn family, Chả cá Hồ Tây is a later chain but preserves the classic preparation: catfish (cá lăng) fillets — or snakehead fish (cá quả) or sheatfish (cá nheo) — marinated in a paste of galangal, fresh turmeric, fermented rice (mẻ), black pepper and fish sauce, then briefly charcoal-grilled on bamboo skewers, brought to the table in a sizzling cast-iron pan with hot oil so diners can finish cooking the fish themselves at their own pace. The standard ritual: lift the fish onto your bowl, add a tangle of rice vermicelli (bún rối), dill, scallion, Vietnamese mint, crushed roasted peanuts, and dip into shrimp paste (mắm tôm) mixed with chili and lime. What distinguishes the West Lake branch is its spacious multi-floor layout with views over West Lake and Trúc Bạch Lake, ideal for larger groups and families with children. Reference price 120,000-200,000 VND per person. The chain has expanded to several branches along Nguyễn Đình Thi and elsewhere in the city, but the original 1 Nguyễn Đình Thi location remains the flagship and the most cited reference for the brand.',
      keywords: 'cha ca ho tay, cha ca nguyen dinh thi, west lake grilled fish, hanoi turmeric fish, catfish hanoi, cha ca la vong cousin, ngũ xã peninsula food, tay ho restaurant, hanoi grilled fish pan',
      sources:
        'https://buulong.com.vn/nha-hang-cha-ca-ngon-ha-noi.html,https://vinwonders.com/vi/wonderpedia/news/banh-tom-ho-tay-ha-noi/'
    }
  },
  {
    vi: {
      topic: 'Nhà hàng Sen Tây Hồ 614 Lạc Long Quân Tây Hồ',
      question: 'Kể về Nhà hàng Sen Tây Hồ ở 614 Lạc Long Quân, phường Nhật Tân, quận Tây Hồ: khu ẩm thực sân vườn 12.000m² lớn nhất Việt Nam, buffet ba miền view Hồ Tây, kiến trúc lấy cảm hứng từ sen.',
      answer:
        'Nhà hàng Sen Tây Hồ tọa lạc tại số 614 đường Lạc Long Quân, phường Nhật Tân, quận Tây Hồ, là khu ẩm thực sân vườn lớn nhất Việt Nam với tổng diện tích lên tới 12.000 m² nằm ngay bên bờ Hồ Tây. Tên gọi và toàn bộ kiến trúc của nhà hàng lấy cảm hứng từ hoa sen — loài hoa gắn liền với văn hóa và ẩm thực đặc trưng của vùng Hồ Tây. Nhà hàng chia thành 3 khu buffet chính: Quốc tế, Hà Nội và Star Palace, đáp ứng nhiều tầng trải nghiệm ẩm thực từ món Việt truyền thống (bún riêu cua, ốc nấu chuối đậu, vịt quay lu Trung Quốc, cá năng nướng muối ớt) đến hải sản cao cấp (tôm hùm đá Australia, sushi cá ngừ, sushi mực, thăn bò nướng, bắp đà điểu nướng). Mức giá buffet dao động rộng từ 38.000 VND (giá tham khảo menu gọi món) đến 2.820.000 VND tùy set và chương trình. Không gian sân vườn thoáng đãng với hồ sen thật, lý tưởng cho tiệc cưới, tiệc công ty, sinh nhật và họp mặt gia đình quy mô lớn. Giờ phục vụ 08:00-22:00 hằng ngày, hotline 1900 6607 hoặc 024 3719 9242. Đây là địa chỉ rất quen thuộc của cư dân Hà Nội mỗi khi cần một địa điểm vừa ăn vừa ngắm Hồ Tây trong không gian mở.',
      keywords: 'nhà hàng sen tây hồ, sen tây hồ 614 lạc long quân, buffet sen tây hồ, sen hồ tây, west lake lotus restaurant, buffet hà nội view hồ, nhà hàng tiệc cưới tây hồ, buffet lớn nhất việt nam, ẩm thực sen hồ tây',
      sources:
        'https://tripi.vn/blog/vi/xep-hang/top-8-nha-hang-san-vuon-dep-nhat-ha-noi-thien-duong-am-thuc-giua-khong-gian-xanh-tripi,https://www.bachhoaxanh.com/kinh-nghiem-hay/27-quan-an-ngon-quan-tay-ho-nhat-dinh-phai-ghe-1468426,https://toplist.vn/top-list/nha-hang-to-chuc-tiec-tat-nien-cuoi-nam-ly-tuong-nhat-tai-quan-tay-ho-ha-noi-37875.htm'
    },
    en: {
      topic: 'Nhà hàng Sen Tây Hồ 614 Lạc Long Quân Tây Hồ',
      question: 'Tell me about Sen Tây Hồ Restaurant at 614 Lạc Long Quân, Nhật Tân Ward, Tây Hồ District: 12,000m² garden complex — the largest in Vietnam, three regional buffet zones with West Lake view, lotus-inspired architecture.',
      answer:
        'Sen Tây Hồ Restaurant sits at 614 Lạc Long Quân Street, Nhật Tân Ward, Tây Hồ District, and is the largest garden-dining complex in Vietnam at 12,000 m², perched right on the shore of West Lake. The name and the entire architectural concept are drawn from the lotus flower — the bloom that has long defined both the landscape and the culinary identity of the West Lake area. The complex is divided into three principal buffet zones: International, Hà Nội and Star Palace, covering a wide spectrum from classic Vietnamese fare (bún riêu cua crab noodle soup, ốc nấu chuối đậu snail stew, bún riêu-style broths, Chinese-style roast duck, salt-and-chili grilled fish) to premium seafood (Australian rock lobster, tuna and squid sushi, grilled beef tenderloin, grilled ostrich loin). Buffet pricing spans a wide range from around 38,000 VND for à-la-carte menu items up to 2,820,000 VND for premium sets. The garden setting features live lotus ponds and is regularly chosen for weddings, corporate parties, birthdays and large family gatherings. Service runs 08:00-22:00 daily, hotline 1900 6607 or 024 3719 9242. The restaurant is a familiar choice for Hà Nội residents who want a venue that combines West Lake views, open-air atmosphere and multi-course dining in one location.',
      keywords: 'sen tay ho restaurant, west lake lotus restaurant, 614 lac long quan, sen buffet hanoi, hanoi garden buffet, west lake buffet, wedding venue tay ho, lotus restaurant vietnam, largest buffet vietnam',
      sources:
        'https://tripi.vn/blog/vi/xep-hang/top-8-nha-hang-san-vuon-dep-nhat-ha-noi-thien-duong-am-thuc-giua-khong-gian-xanh-tripi,https://www.bachhoaxanh.com/kinh-nghiem-hay/27-quan-an-ngon-quan-tay-ho-nhat-dinh-phai-ghe-1468426,https://toplist.vn/top-list/nha-hang-to-chuc-tiec-tat-nien-cuoi-nam-ly-tuong-nhat-tai-quan-tay-ho-ha-noi-37875.htm'
    }
  },
  {
    vi: {
      topic: 'Bún chả Mai Anh 47 Xuân Diệu Tây Hồ',
      question: 'Kể về Bún chả Mai Anh ở 47 Xuân Diệu, phường Quảng An, quận Tây Hồ: quán địa phương sát Hồ Tây, chả viên nướng than, nước mắm chua ngọt vừa vị, giá bình dân 40.000 VND/suất.',
      answer:
        'Bún chả Mai Anh là quán bún chả thuộc dạng "must-try" của quận Tây Hồ, toạ lạc tại số 47 phố Xuân Diệu, phường Quảng An — con đường ven Hồ Tây nổi tiếng với hàng cây cổ thụ và nhiều quán café view hồ. Quán có không gian nhỏ nhưng sạch sẽ, giá một suất bún chả chỉ từ 40.000 VND, phù hợp cho cả dân địa phương lẫn khách du lịch. Điểm được yêu thích nhất là chả viên nướng trên than hoa, thịt lợn tươi xay nhuyễn trộn với mỡ, nướng vàng ruộm bên ngoài, bên trong vẫn mềm và ngọt; phần nước chấm được pha rất vừa miệng, cân bằng giữa vị chua của chanh, ngọt của đường, mặn của nước mắm và cay của ớt tươi. Bún tươi được trụng mềm, rau sống đi kèm gồm xà lách, húng láng, kinh giới, tía tô. Quán mở cửa từ 07:00-22:00 hằng ngày, thường đông nhất vào khung 18:00-21:00 tối và trưa Chủ nhật. Bún chả Mai Anh xuất hiện trong nhiều bảng xếp hạng uy tín (toplist, bloganchoi, hanoireview) trong top các quán bún chả ngon nhất Tây Hồ, là lựa chọn lý tưởng cho thực khách muốn thưởng thức bún chả Hà Nội chuẩn vị mà không phải chen lấn ở các quán phố cổ.',
      keywords: 'bún chả mai anh, bún chả xuân diệu, bún chả tây hồ, bun cha mai anh, bun cha tay ho, west lake bun cha, hanoi grilled pork noodle, quán bún chả quảng an, ăn gì ở quảng an',
      sources:
        'https://bloganchoi.com/quan-bun-cha-ngon-ha-noi/,https://hanoireview.vn/topAZ/quan-bun-cha-tai-q-tay-ho,https://triptap.com/places/vn/hanoi/tay-ho/bun-cha-mai-anh-t00cff92'
    },
    en: {
      topic: 'Bún chả Mai Anh 47 Xuân Diệu Tây Hồ',
      question: 'Tell me about Bún chả Mai Anh at 47 Xuân Diệu Street, Quảng An Ward, Tây Hồ District: local shop by West Lake, charcoal-grilled pork patties, balanced sweet-sour fish sauce dipping broth, affordable 40,000 VND/portion.',
      answer:
        'Bún chả Mai Anh is widely regarded as a must-try grilled-pork-noodle shop in Tây Hồ District, located at 47 Xuân Diệu Street, Quảng An Ward — the tree-lined lakeside road famous for its old-growth trees and West Lake-view cafés. The shop is compact but clean, with portions starting at just 40,000 VND, making it popular with both neighbourhood residents and travellers. Its signature is the charcoal-grilled pork patty: fresh minced pork mixed with a touch of pork fat, grilled over real charcoal until the outside is golden and lightly smoky while the inside stays soft and juicy. The dipping broth is carefully balanced — sour from fresh lime, sweet from sugar, salty from fish sauce, with a clean chilli heat — poured generously over a bed of fresh rice vermicelli. The accompanying herb basket typically includes lettuce, Vietnamese mint, sweet basil and perilla. Open 07:00-22:00 daily, with peak crowds around 18:00-21:00 and Sunday lunch. Mai Anh regularly appears in reputable local rankings (toplist, bloganchoi, hanoireview) among the top bún chả shops in Tây Hồ, offering diners an authentic Hà Nội grilled-pork-noodle experience without the crowds of the Old Quarter venues.',
      keywords: 'bun cha mai anh, xuan dieu bun cha, bun cha tay ho, west lake bun cha, hanoi grilled pork noodle, quang an food, tay ho district food, hanoi bun cha authentic, char siu noodle hanoi',
      sources:
        'https://bloganchoi.com/quan-bun-cha-ngon-ha-noi/,https://hanoireview.vn/topAZ/quan-bun-cha-tai-q-tay-ho,https://triptap.com/places/vn/hanoi/tay-ho/bun-cha-mai-anh-t00cff92'
    }
  },
  {
    vi: {
      topic: 'Maison de Tet Decor 58 Từ Hoa Tây Hồ',
      question: 'Kể về Maison de Tet Decor ở 58 Từ Hoa, phường Quảng An, quận Tây Hồ: biệt thự Pháp view Hồ Tây, cà phê organic Việt-Âu, hơn 400 loại cà phê, không gian nghệ thuật cho cư dân nước ngoài.',
      answer:
        'Maison de Tet Decor tọa lạc trong biệt thự Pháp cổ tại số 58 phố Từ Hoa, phường Quảng An, quận Tây Hồ, là một trong những quán café nổi tiếng nhất khu vực Hồ Tây và là địa chỉ quen thuộc của cộng đồng expat cùng du khách quốc tế yêu thích không gian kiểu Pháp-Việt. Quán mang đậm phong cách Việt cổ với nội thất gỗ, đèn vàng, tranh dân gian và một khoảng sân vườn yên tĩnh, tạo cảm giác ấm cúng tách biệt khỏi sự ồn ào của phố Tây bên ngoài. Thực đơn đa dạng với hơn 400 loại cà phê (trong đó nổi bật là cà phê organic rang xay thủ công tại chỗ), cùng các món ăn Việt Nam và châu Âu hữu cơ, gluten-free phục vụ bữa sáng muộn (brunch), bữa trưa và bữa tối nhẹ. Maison de Tet Decor thuộc hệ thống Tet Lifestyle Collection (info@tet-lifestyle-collection.com), mở cửa 08:00-20:00 hằng ngày, điện thoại 024 3823 9722. Quán thường xuyên có workshop, triển lãm nhỏ và sự kiện văn hóa, là điểm hẹn cho người nước ngoài sống quanh Hồ Tây muốn tìm không gian café yên bình, đậm chất Hà Nội nhưng vẫn mang hơi hướng Pháp.',
      keywords: 'maison de tet decor, café từ hoa, café tây hồ view hồ, biệt thự pháp hồ tây, tet lifestyle collection, west lake cafe french villa, hanoi brunch cafe, cafe organic hanoi, expat cafe tay ho',
      sources:
        'https://mytour.vn/vi/blog/am-thuc/top-13-quan-ca-phe-duoc-yeu-thich-phuong-tay-ho-ha-noi-mytour.html,https://www.arrivalguides.com/en/Travelguide/HANOI/cafes/maison-de-tet-decor-111253'
    },
    en: {
      topic: 'Maison de Tet Decor 58 Từ Hoa Tây Hồ',
      question: 'Tell me about Maison de Tet Decor at 58 Từ Hoa Street, Quảng An Ward, Tây Hồ District: French colonial villa by West Lake, organic Vietnamese-European coffee with 400+ varieties, artsy space popular with expats.',
      answer:
        'Maison de Tet Decor occupies a charming French colonial villa at 58 Từ Hoa Street, Quảng An Ward, Tây Hồ District, and is one of the best-known cafés on the West Lake shore — a familiar haunt for the area\'s large expat community and for international travellers who love the French-Vietnamese atmosphere. The interior leans into old-Vietnam charm: warm wooden furniture, soft amber lighting, folk art on the walls, and a quiet garden patio that feels cut off from the busy streets just beyond the gate. The menu is unusually broad, featuring more than 400 coffee options — including house-roasted organic beans — alongside organic and gluten-free Vietnamese and European dishes suitable for late breakfast, lunch and light dinner. The café is part of the Tet Lifestyle Collection (info@tet-lifestyle-collection.com), open daily 08:00-20:00, phone 024 3823 9722. The space regularly hosts workshops, small art exhibitions and cultural events, making it a go-to meeting point for the West Lake expat crowd and for anyone seeking a peaceful café that captures both old Hà Nội soul and French-colonial elegance.',
      keywords: 'maison de tet decor, tu hoa street cafe, west lake french cafe, tay ho cafe, tet lifestyle collection, hanoi brunch cafe, expat cafe tay ho, organic coffee hanoi, french villa hanoi',
      sources:
        'https://mytour.vn/vi/blog/am-thuc/top-13-quan-ca-phe-duoc-yeu-thich-phuong-tay-ho-ha-noi-mytour.html,https://www.arrivalguides.com/en/Travelguide/HANOI/cafes/maison-de-tet-decor-111253'
    }
  }
];

function escape(s) {
  return s.replace(/'/g, "''");
}

const rows = [];
for (const v of venues) {
  for (const lang of ['vi', 'en']) {
    const e = v[lang];
    rows.push(
      `INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at) VALUES (gen_random_uuid(), 'food', '${escape(e.topic)}', '${escape(e.question)}', '${escape(e.answer)}', '${escape(e.keywords)}', '${lang}', '${escape(e.sources)}', true, now());`
    );
  }
}

const header = `-- =============================================================
-- V-32.21 -- KB food Tay Ho (West Lake district)
-- =============================================================
-- V-32.21 = Tay Ho district comprehensive pass. Ven West Lake spine
-- (Thanh Nien + Phu Tay Ho cluster + Lac Long Quan + Xuan Dieu + Tu Hoa).
--
-- 6 venues × vi+en = 12 rows:
--  1. Banh tom Ho Tay        (1 Thanh Nien)         icon, view Tran-Cong-Phoca pagoda
--  2. Banh tom Hoa Nha       (49 Ngo 50 DT Mai)     Phu Tay Ho gate, longest-running
--  3. Cha ca Ho Tay          (1 Nguyen Dinh Thi)    catfish in cast-iron pan, lake view
--  4. Nha hang Sen Tay Ho    (614 Lac Long Quan)    12,000m² garden buffet, largest VN
--  5. Bun cha Mai Anh        (47 Xuan Dieu)         local grilled pork, 40k VND
--  6. Maison de Tet Decor    (58 Tu Hoa)            French villa café, expat favorite
--
-- Skip (out of scope or already covered):
--   - Pho cuon Ngu Xa (Ba Dinh - V-32.23)
--   - Banh tom Thanh Mai/Truc May (same Phu Tay Ho cluster as Hoa Nha - kept 1 representative)
--
-- Sources (tier 2, no Wikipedia vi/en for individual shops):
--   - vietnammm.com, mia.vn, greensm.com, vinwonders.com, vietnamairlines.com
--   - tripi.vn, bachhoaxanh.com, toplist.vn, bloganchoi.com, hanoireview.vn
--   - arrivalguides.com, mytour.vn, triptap.com, buulong.com.vn
--
-- Run:
--   docker exec -i vitale_db psql -U postgres -d vitale_db \\
--     -v ON_ERROR_STOP=1 -f /tmp/insert_kb_v021.sql

BEGIN;

DELETE FROM hanoi_knowledge
WHERE category = 'food'
  AND topic IN (
    'Bánh tôm Hồ Tây 1 Thanh Niên Tây Hồ',
    'Bánh tôm Hoà Nhã 49 Đặng Thai Mai Tây Hồ',
    'Chả cá Hồ Tây 1 Nguyễn Đình Thi Tây Hồ',
    'Nhà hàng Sen Tây Hồ 614 Lạc Long Quân Tây Hồ',
    'Bún chả Mai Anh 47 Xuân Diệu Tây Hồ',
    'Maison de Tet Decor 58 Từ Hoa Tây Hồ'
  );

`;

const sql = header + rows.join('\n\n') + '\n\nCOMMIT;\n';

const outPath = path.join(__dirname, 'insert_kb_v021.sql');
fs.writeFileSync(outPath, sql, { encoding: 'utf8' });
console.log(`Wrote ${outPath} (${sql.length} chars, ${rows.length} INSERTs)`);