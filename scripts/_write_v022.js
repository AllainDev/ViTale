// scripts/_write_v022.js — V-32.22 Phố Tây (French Quarter) 6 venues × vi+en
const fs = require('fs');
const path = require('path');

const venues = [
  {
    vi: {
      topic: 'La Verticale 19 Ngô Văn Sở Hoàn Kiếm',
      question: 'Kể về nhà hàng La Verticale ở 19 Ngô Văn Sở, phường Trần Hưng Đạo, quận Hoàn Kiếm: ẩm thực Pháp–Việt fine dining của đầu bếp Didier Corlou, biệt thự Pháp 1930, giá 600.000–2.000.000 VND/người.',
      answer:
        'La Verticale tọa lạc tại số 19 phố Ngô Văn Sở, phường Trần Hưng Đạo, quận Hoàn Kiếm, là một trong những nhà hàng Pháp–Việt fine dining nổi tiếng nhất Hà Nội, do đầu bếp Pháp Didier Corlou – người cũng sáng lập Madame Hien vào năm 2010 – làm chủ và vận hành. Nhà hàng nằm trong một ngôi biệt thự kiến trúc Pháp–Đông Dương xây dựng từ những năm 1930, không gian sang trọng với 2 tầng, sức chứa khoảng 50 khách, phù hợp cho bữa tối lãng mạn, tiệc công ty và sự kiện riêng. Thực đơn kết hợp tinh tế giữa kỹ thuật Pháp và gia vị Việt, với những món đặc trưng như pâté gan ngỗng Hà Nội 5 gia vị, ratatouille, lá atisô Đà Lạt, cari Hạ Long, bò sốt me-rife vùng Mekong sorbet. Giá tham khảo 600.000–2.000.000 VND/người hoặc 300.000–770.000 VND/người tuỳ set, hotline 024 3944 6317. Giờ mở cửa 11:30–14:00 và 18:00–22:00 (một số nguồn ghi nhận tạm đóng cửa nhưng phần lớn nguồn uy tín vẫn liệt kê đang hoạt động). Đây là lựa chọn hàng đầu cho du khách muốn thưởng thức ẩm thực Pháp tinh tế giữa lòng khu phố Pháp cổ Hà Nội.',
      keywords: 'la verticale, nhà hàng pháp hà nội, didier corlou, pháp việt fine dining, biệt thự pháp 1930, ngô văn sở, french restaurant hanoi, khu pho tay, didier corlou restaurant',
      sources:
        'https://pasgo.vn/kham-pha/top-10-nha-hang-phap-ngon-noi-tieng-tot-nhat-o-ha-noi-411,https://quananngonhanoi.com/top-10-nha-hang-phap-noi-tieng-nhat-o-ha-noi/,https://www.odysseahotels.com/ja/destination/ha-noi/,https://www.tripexpert.com/hanoi/restaurants/la-verticale'
    },
    en: {
      topic: 'La Verticale 19 Ngô Văn Sở Hoàn Kiếm',
      question: 'Tell me about La Verticale restaurant at 19 Ngô Văn Sở, Trần Hưng Đạo Ward, Hoàn Kiếm District: Franco-Vietnamese fine dining by chef Didier Corlou, 1930s French-Indochinese villa, 600,000–2,000,000 VND per person.',
      answer:
        'La Verticale sits at 19 Ngô Văn Sở Street, Trần Hưng Đạo Ward, Hoàn Kiếm District, and is among Hà Nội\'s most celebrated French–Vietnamese restaurants, owned and run by French chef Didier Corlou — the same founder who opened Madame Hien in 2010. The restaurant occupies a 1930s French-Indochinese villa, with two dining floors accommodating roughly 50 guests in a refined setting that suits romantic dinners, corporate entertaining and private events. The menu skillfully marries French technique with Vietnamese spice, featuring items like pâté de foie gras "Five Spices of Hà Nội", ratatouille, artichoke leaves from Đà Lạt, Hạ Long-style curry, tamarind-glazed veal, and Mekong fruit sorbet. Reference price 600,000–2,000,000 VND per person (or 300,000–770,000 VND for à la carte), hotline 024 3944 6317. Service hours 11:30–14:00 and 18:00–22:00 (a few listings mark it temporarily closed, but most authoritative guides still list it as operating). It is the top recommendation for visitors who want refined French dining in the heart of Hà Nội\'s old French Quarter.',
      keywords: 'la verticale, french restaurant hanoi, didier corlou, franco vietnamese fine dining, french indochina villa, ngo van so street, pho tay hanoi, hanoi haute cuisine, french chef hanoi',
      sources:
        'https://pasgo.vn/kham-pha/top-10-nha-hang-phap-ngon-noi-tieng-tot-nhat-o-ha-noi-411,https://quananngonhanoi.com/top-10-nha-hang-phap-noi-tieng-nhat-o-ha-noi/,https://www.odysseahotels.com/ja/destination/ha-noi/,https://www.tripexpert.com/hanoi/restaurants/la-verticale'
    }
  },
  {
    vi: {
      topic: 'Pizza 4P’s Tràng Tiền 43 Tràng Tiền Hoàn Kiếm',
      question: 'Kể về Pizza 4P’s Tràng Tiền ở 43 Tràng Tiền, phường Tràng Tiền, quận Hoàn Kiếm: chuỗi pizza Nhật–Việt nổi tiếng do 2 vợ chồng người Nhật sáng lập, phô mai mozzarella làm tại trang trại Đà Lạt, mở cửa 10:00–23:00.',
      answer:
        'Pizza 4P’s Tràng Tiền là cơ sở gốc và là flagship của chuỗi nhà hàng Pizza 4P’s, đặt tại số 43 phố Tràng Tiền, phường Tràng Tiền, quận Hoàn Kiếm, ngay trung tâm khu phố Pháp cổ Hà Nội. Thương hiệu Pizza 4P’s do hai vợ chồng người Nhật Yosuke Masuko và Sanae Masuko sáng lập năm 2010, nổi bật với triết lý "Delivering Wow, Sharing Happiness" và quy trình làm phô mai mozzarella tươi ngay tại trang trại riêng ở Đà Lạt, đảm bảo độ tươi và chất lượng cao nhất cho từng chiếc pizza. Thực đơn đa dạng gồm pizza phô mai burrata, pizza hải sản (tôm hùm, mực, cá ngừ), pasta handmade, salad và các món Âu–Á–Ý–Nhật pha trộn. Không gian nhà hàng thiết kế hiện đại, ấm cúng với 2 tầng, sức chứa khoảng 20 người lớn. Giờ mở cửa 10:00–23:00 hằng ngày, hotline 028 3622 0500. Trên toàn quốc Pizza 4P’s có hơn 20 cơ sở, trong đó Hà Nội có các chi nhánh Tràng Tiền, Bảo Khánh, Phan Kế Bính, Lotte Center, Âu Cơ, Vincom Phạm Ngọc Thạch, Aeon Hà Đông, Ciputra, Indochina Plaza, Hoàng Thành Tower.',
      keywords: 'pizza 4ps tràng tiền, pizza 4ps hà nội, pizza nhật việt, mozza đà lạt, pizza burrata, pizza hải sản hà nội, 43 tràng tiền, pho tay restaurant, italian pizza vietnam',
      sources:
        'https://tripday.vn/review/pizza-4ps-ha-noi/,https://www.foody.vn/ha-noi/pizza-4p-s-pizza-kieu-nhat-trang-tien,https://www.lifelink.vn/brand/pizza-4p-s-p31145,https://pizza4ps.com/'
    },
    en: {
      topic: 'Pizza 4P’s Tràng Tiền 43 Tràng Tiền Hoàn Kiếm',
      question: 'Tell me about Pizza 4P\'s Tràng Tiền at 43 Tràng Tiền Street, Tràng Tiền Ward, Hoàn Kiếm District: Japanese-Vietnamese pizza chain founded by the Masuko family, mozzarella made at their Đà Lạt farm, daily 10:00–23:00.',
      answer:
        'Pizza 4P\'s Tràng Tiền is the flagship and original branch of the Pizza 4P\'s chain, located at 43 Tràng Tiền Street, Tràng Tiền Ward, Hoàn Kiếm District, right in the heart of Hà Nội\'s old French Quarter. The Pizza 4P\'s brand was founded in 2010 by Japanese couple Yosuke and Sanae Masuko, and stands out for its "Delivering Wow, Sharing Happiness" philosophy and its in-house mozzarella cheese made fresh at the brand\'s own farm in Đà Lạt — guaranteeing the freshest, highest-quality cheese on every pizza. The menu includes burrata pizza, seafood pizza (lobster, squid, tuna), handmade pasta, salads and a creative East-meets-West fusion of Italian, Japanese, Asian and European dishes. The Tràng Tiền branch is designed in a modern, warm style across two floors with a capacity of roughly 20 adult guests. Open daily 10:00–23:00, hotline 028 3622 0500. Pizza 4P\'s now operates more than 20 restaurants nationwide; Hà Nội branches include Tràng Tiền, Bảo Khánh, Phan Kế Bính, Lotte Center, Âu Cơ, Vincom Phạm Ngọc Thạch, Aeon Hà Đông, Ciputra, Indochina Plaza and Hoàng Thành Tower.',
      keywords: 'pizza 4ps trang tien, pizza 4ps hanoi, japanese vietnamese pizza, mozzarella da lat, burrata pizza hanoi, seafood pizza hanoi, 43 trang tien, pho tay restaurant, italian pizza vietnam',
      sources:
        'https://tripday.vn/review/pizza-4ps-ha-noi/,https://www.foody.vn/ha-noi/pizza-4p-s-pizza-kieu-nhat-trang-tien,https://www.lifelink.vn/brand/pizza-4p-s-p31145,https://pizza4ps.com/'
    }
  },
  {
    vi: {
      topic: 'Cosa Nostra 24 Tông Đản Hoàn Kiếm',
      question: 'Kể về nhà hàng Cosa Nostra ở 24 Tông Đản, phường Tràng Tiền, quận Hoàn Kiếm: Ý giản dị với pizza, pasta, bánh chưng rán phong cách Ý, giá 50.000–200.000 VND, mở 08:00–23:00.',
      answer:
        'Cosa Nostra tọa lạc tại số 24 phố Tông Đản, phường Tràng Tiền, quận Hoàn Kiếm, là nhà hàng Ý nổi tiếng giữa lòng khu phố Pháp cổ Hà Nội, được các trang ẩm thực như tripi.vn, mytour.vn, toplist.vn đánh giá cao. Không gian nhà hàng thiết kế sang trọng nhưng ấm cúng, nằm ở góc phố Tông Đản — con phố nhỏ yên tĩnh nối liền khu vực Nhà hát Lớn với Hồ Hoàn Kiếm. Thực đơn Cosa Nostra đa dạng với pasta kiểu Ý (carbonara, mì Ý sốt kem nấm, mì Ý sốt cà chua rượu vang), pizza hải sản, sườn nướng BBQ, và đặc biệt là món "bánh chưng rán phong cách Ý" — phiên bản sáng tạo kết hợp giữa truyền thống Việt và kỹ thuật Ý, được nhiều tạp chí ẩm thực khen ngợi. Giá dao động 50.000–200.000 VND/người (một số món pizza-pasta 60.000–130.000 VND/phần), rất hợp lý cho khu trung tâm. Giờ mở cửa 08:00–23:00 hằng ngày, đông khách nhất vào khung 12:00 trưa, hotline 092 3652 424, email cosanostra24tongdan@gmail.com. Đây là điểm đến quen thuộc của sinh viên, dân văn phòng và du khách quốc tế muốn thưởng thức Ý chuẩn vị giữa trung tâm Hà Nội.',
      keywords: 'cosa nostra, nhà hàng ý hà nội, mì ý tông đản, bánh chưng rán kiểu ý, pizza italy hanoi, 24 tông đản, nhà hàng italia, pasta carbonara hanoi, pho tay ý restaurant',
      sources:
        'https://tripi.vn/blog/vi/kinh-nghiem-hay/top-10-quan-mi-tron-hap-dan-thu-hut-dong-dao-du-khach-tai-ha-noi-tripi,https://toplist.vn/top-list/quan-an-nha-hang-view-tren-cao-ngam-toan-canh-ha-noi-23025.htm,https://www.tripi.vn/blog/vi/xep-hang/7-dia-diem-thuong-thuc-banh-chung-ran-dam-vi-ha-thanh-tripi,https://vietnammm.com/quan-mi-y-ngon-ha-noi/'
    },
    en: {
      topic: 'Cosa Nostra 24 Tông Đản Hoàn Kiếm',
      question: 'Tell me about Cosa Nostra restaurant at 24 Tông Đản Street, Tràng Tiền Ward, Hoàn Kiếm District: casual Italian with pizza, pasta, fried bánh chưng Italian-style, 50,000–200,000 VND, daily 08:00–23:00.',
      answer:
        'Cosa Nostra sits at 24 Tông Đản Street, Tràng Tiền Ward, Hoàn Kiếm District, and is a well-loved Italian restaurant in the heart of Hà Nội\'s old French Quarter, ranked by tripi.vn, mytour.vn, toplist.vn and other guides. The interior is elegant yet cozy, located on a quiet corner of Tông Đản — the small street that connects the Hanoi Opera House area with Hoàn Kiếm Lake. The menu spans Italian classics — carbonara, creamy mushroom pasta, tomato-wine spaghetti, seafood pizza, grilled BBQ ribs — plus the signature "fried bánh chưng Italian-style", a creative fusion dish that reworks the traditional Vietnamese sticky-rice cake in Italian technique and has been praised by several food magazines. Pricing ranges from 50,000–200,000 VND per person (most pasta and pizza portions 60,000–130,000 VND), a reasonable level for the city center. Open daily 08:00–23:00 with the lunch rush around 12:00, hotline 092 3652 424, email cosanostra24tongdan@gmail.com. Cosa Nostra is a regular haunt for students, office workers and international visitors who want reliably good Italian food in central Hà Nội.',
      keywords: 'cosa nostra, italian restaurant hanoi, pasta tong dan, fried banh chung italian style, italian pizza hanoi, 24 tong dan, italian restaurant vietnam, carbonara hanoi, pho tay italian',
      sources:
        'https://tripi.vn/blog/vi/kinh-nghiem-hay/top-10-quan-mi-tron-hap-dan-thu-hut-dong-dao-du-khach-tai-ha-noi-tripi,https://toplist.vn/top-list/quan-an-nha-hang-view-tren-cao-ngam-toan-canh-ha-noi-23025.htm,https://www.tripi.vn/blog/vi/xep-hang/7-dia-diem-thuong-thuc-banh-chung-ran-dam-vi-ha-thanh-tripi,https://vietnammm.com/quan-mi-y-ngon-ha-noi/'
    }
  },
  {
    vi: {
      topic: 'Highway 4 5 Hàng Tre Hoàn Kiếm',
      question: 'Kể về nhà hàng Highway 4 ở 5 Hàng Tre, phường Đồng Xuân, quận Hoàn Kiếm: ẩm thực Việt fusion với rượu Son Tinh đặc trưng, chả giò cá lăng signature, mở 11:00–23:00, sức chứa 150 khách.',
      answer:
        'Highway 4 là chuỗi nhà hàng Việt fusion nổi tiếng tại Hà Nội, với cơ sở gốc tại số 5 phố Hàng Tre, phường Đồng Xuân, quận Hoàn Kiếm, ngay sát Hồ Hoàn Kiếm và khu phố cổ. Thương hiệu Highway 4 ra đời từ năm 1998, được biết đến với triết lý "ẩm thực Việt fusion" kết hợp công thức truyền thống với nguyên liệu và kỹ thuật hiện đại, đặc biệt nổi tiếng với món chả giò cá lăng (catfish spring rolls) signature. Ngoài ra Highway 4 còn tự sản xuất dòng rượu truyền thống Son Tinh (3 vị: Rượu nếp, Rượu lai, Rượu Mẫn), được phục vụ tại quán và bán rộng rãi trên thị trường. Thực đơn rất đa dạng với hơn 100 món Việt, phù hợp cho nhóm đông người và cả thực khách Việt lẫn quốc tế muốn khám phá ẩm thực Việt an toàn, dễ ăn. Không gian nhà hàng 2 tầng với sức chứa khoảng 150 khách, mở cửa 11:00–23:00 hằng ngày, hotline 024 3926 4200. Highway 4 hiện có 5 cơ sở trên Hà Nội, trong đó cơ sở Hàng Tre được các travel guide quốc tế như Travelfish xếp vào nhóm nhà hàng "Hanoi night out" kinh điển.',
      keywords: 'highway 4 hà nội, nhà hàng việt fusion, son tinh liquor, chả giò cá lăng, 5 hàng tre, highway 4 restaurant, vietnamese fusion hanoi, catfish spring rolls, son tinh',
      sources:
        'https://www.travelfish.org/eatandmeet/vietnam/hanoi_and_surrounds/hanoi/hanoi/eat,https://www.exotravel.com/assets/content/destinations/files/Restaurant_Guide_List_in_Hanoi_-_Updated_Oct18.pdf,https://www.rustycompass.com/vietnam-travel-guide-233/hanoi-5/eating-16/vietnamese-52,https://highway4.com/en/locations/5hangtre.html'
    },
    en: {
      topic: 'Highway 4 5 Hàng Tre Hoàn Kiếm',
      question: 'Tell me about Highway 4 restaurant at 5 Hàng Tre Street, Đồng Xuân Ward, Hoàn Kiếm District: Vietnamese fusion cuisine with house Son Tinh liquor, signature catfish spring rolls, 11:00–23:00, 150-seat capacity.',
      answer:
        'Highway 4 is a well-known Vietnamese fusion chain in Hà Nội, with its original location at 5 Hàng Tre Street, Đồng Xuân Ward, Hoàn Kiếm District, right next to Hoàn Kiếm Lake and the Old Quarter. Founded in 1998, the brand pioneered the "Vietnamese fusion" concept, blending traditional recipes with modern ingredients and techniques — most famously its signature catfish spring rolls (chả giò cá lăng). The restaurant also produces its own line of Son Tinh traditional rice liquors (three flavours: Népghe, Lai and Mẫn), served on site and distributed widely. The menu spans more than 100 Vietnamese dishes, well suited to large groups and to both Vietnamese diners and international visitors who want a friendly, approachable introduction to local cuisine. The two-storey flagship can seat roughly 150 guests and is open daily 11:00–23:00, hotline 024 3926 4200. Highway 4 now operates five Hà Nội branches, with the Hàng Tre location consistently ranked by international guides such as Travelfish as a classic "Hanoi night out" pick.',
      keywords: 'highway 4 hanoi, vietnamese fusion restaurant, son tinh liquor, catfish spring rolls, 5 hang tre, highway 4 restaurant, vietnamese fusion hanoi, son tinh rice liquor, hanoi night out',
      sources:
        'https://www.travelfish.org/eatandmeet/vietnam/hanoi_and_surrounds/hanoi/hanoi/eat,https://www.exotravel.com/assets/content/destinations/files/Restaurant_Guide_List_in_Hanoi_-_Updated_Oct18.pdf,https://www.rustycompass.com/vietnam-travel-guide-233/hanoi-5/eating-16/vietnamese-52,https://highway4.com/en/locations/5hangtre.html'
    }
  },
  {
    vi: {
      topic: 'Sofitel Metropole Le Beaulieu 15 Ngô Quyền Hoàn Kiếm',
      question: 'Kể về nhà hàng Le Beaulieu ở Sofitel Legend Metropole Hà Nội, 15 Ngô Quyền, phường Tràng Tiền, quận Hoàn Kiếm: nhà hàng Pháp đầu tiên và lâu đời nhất Hà Nội từ 1901, khách sạn 5 sao lịch sử đón nhiều nguyên thủ và nhân vật nổi tiếng.',
      answer:
        'Le Beaulieu là nhà hàng Pháp đầu tiên và lâu đời nhất Hà Nội, tọa lạc tại tầng 1 của khách sạn Sofitel Legend Metropole Hà Nội, số 15 phố Ngô Quyền, phường Tràng Tiền, quận Hoàn Kiếm — ngay góc ngã tư với đường Tràng Tiền, cách Nhà hát Lớn Hà Nội chỉ 160 m và cách Hồ Hoàn Kiếm chưa đầy 500 m. Khách sạn Metropole được xây dựng từ năm 1901 bởi hai nhà đầu tư người Pháp, là khách sạn 5 sao đầu tiên và lâu đời nhất Hà Nội, hiện có 364 phòng chia thành 2 khu: Metropole cổ và Opera mới. Trong thời kỳ chiến tranh Việt Nam, khách sạn đón tiếp nhiều chính trị gia, nhà ngoại giao và nhân vật quốc tế nổi tiếng; khu hầm trú bom được phát hiện lại khi trùng tu tòa nhà vào năm 2012. Le Beaulieu phục vụ ẩm thực Pháp cổ điển trong không gian tân cổ điển sang trọng, thực đơn cập nhật theo mùa với nguyên liệu nhập khẩu và địa phương, giá tham khảo 1.200.000–2.500.000 VND/set. Khách sạn còn có Spices Garden (ẩm thực Hà Nội), 3 quầy bar, 5 phòng chức năng, hồ bơi nước nóng, spa Angelina cocktail bar, sảnh whisky. Hotline 024 3826 6919, email h1555@sofitel.com.',
      keywords: 'sofitel metropole hà nội, le beaulieu, nhà hàng pháp đầu tiên hà nội, khách sạn 1901, phố ngô quyền, sofitel legend metropole, french restaurant hanoi, historic hotel hanoi, le beaulieu restaurant',
      sources:
        'https://toplist.vn/top-list/khach-san-va-resort-sang-trong-bac-nhat-tai-ha-noi-26222.htm,https://exotic.vn/top-nhung-khach-san-5-sao-tai-ha-noi/,https://hanoireview.vn/topAZ/khach-san-5-sao-tai-ha-no,https://toplist.vn/top-list/khach-san-5-sao-sang-trong-nhat-ha-noi-3021.htm'
    },
    en: {
      topic: 'Sofitel Metropole Le Beaulieu 15 Ngô Quyền Hoàn Kiếm',
      question: 'Tell me about Le Beaulieu restaurant inside the Sofitel Legend Metropole Hanoi hotel at 15 Ngô Quyền Street, Tràng Tiền Ward, Hoàn Kiếm District: Hà Nội\'s first and longest-running French restaurant since 1901, historic 5-star hotel that has hosted many heads of state and famous figures.',
      answer:
        'Le Beaulieu is the first and longest-running French restaurant in Hà Nội, located on the ground floor of the Sofitel Legend Metropole Hanoi hotel at 15 Ngô Quyền Street, Tràng Tiền Ward, Hoàn Kiếm District — at the corner of Ngô Quyền and Tràng Tiền, just 160 m from the Hanoi Opera House and less than 500 m from Hoàn Kiếm Lake. The Metropole was built in 1901 by two French investors, making it the first 5-star hotel in the city and the oldest still in operation; it now offers 364 rooms split between the heritage Metropole wing and the newer Opera wing. During the Vietnam War years, the hotel hosted a long list of statesmen, diplomats and international celebrities, and the wartime bomb shelter was rediscovered during a 2012 renovation. Le Beaulieu serves classical French cuisine in an elegant neo-classical setting, with a seasonal menu drawing on imported and local ingredients, reference price 1,200,000–2,500,000 VND per set. The hotel also runs Spices Garden (Hà Nội cuisine), three bars, five function rooms, a heated pool and spa; signature outlets include the Angelina cocktail bar and the whisky lounge. Hotline 024 3826 6919, email h1555@sofitel.com.',
      keywords: 'sofitel metropole hanoi, le beaulieu, hanoi first french restaurant, 1901 hotel, ngo quyen street, sofitel legend metropole, french restaurant hanoi, historic hotel hanoi, le beaulieu fine dining',
      sources:
        'https://toplist.vn/top-list/khach-san-va-resort-sang-trong-bac-nhat-tai-ha-noi-26222.htm,https://exotic.vn/top-nhung-khach-san-5-sao-tai-ha-noi/,https://hanoireview.vn/topAZ/khach-san-5-sao-tai-ha-no,https://toplist.vn/top-list/khach-san-5-sao-sang-trong-nhat-ha-noi-3021.htm'
    }
  },
  {
    vi: {
      topic: 'Quán Ăn Ngon 34 Phan Đình Phùng Ba Đình',
      question: 'Kể về Quán Ăn Ngon ở 34 Phan Đình Phùng, phường Quán Thánh, quận Ba Đình: chuỗi nhà hàng Việt nổi tiếng gom 300 món ba miền, không gian Á Đông sang trọng, từng được CNN vinh danh, giờ mở 06:45–22:00.',
      answer:
        'Quán Ăn Ngon là chuỗi nhà hàng Việt nổi tiếng bậc nhất Hà Nội, với cơ sở tại số 34 phố Phan Đình Phùng, phường Quán Thánh, quận Ba Đình — thuộc khu phố Pháp cổ gần Lăng Chủ tịch Hồ Chí Minh và Phủ Toàn Quyền cũ. Thương hiệu Quán Ăn Ngon ra đời từ năm 2001 tại địa chỉ gốc 18 Phan Bội Châu (Hoàn Kiếm, hiện đóng cửa), sau đó mở rộng thành chuỗi với các cơ sở ở 34 Phan Đình Phùng (Ba Đình), 25T2 Hoàng Đạo Thúy (Cầu Giấy), 72 Nguyễn Trãi (Thanh Xuân) và Ngon Phố tại Aeon Mall Long Biên. Thực đơn tập hợp hơn 300 món ăn ba miền Bắc–Trung–Nam, từ bún riêu cua, bún chả, bún thang, phở, nem rán, đến các món cố đô Huế và món Nam Bộ. Cơ sở 34 Phan Đình Phùng có không gian Á Đông yên bình và sang trọng với phòng riêng cho gia đình đông người, mở cửa 06:45–22:00 hằng ngày, hotline 0903 246 963, website ngonhanoi.com.vn. Quán Ăn Ngon đã nhiều lần được CNN và các trang du lịch quốc tế giới thiệu trong danh sách điểm đến ẩm thực không thể bỏ qua tại Hà Nội.',
      keywords: 'quán ăn ngon, 34 phan đình phùng, ba đình, nhà hàng việt hà nội, 300 món ba miền, bún riêu, bún chả, quán ngon, vietnamese restaurant hanoi, CNN vietnam food',
      sources:
        'https://dantri.com.vn/du-lich/nha-hang-viet-len-bao-my-1404192479.htm,https://ngoisao.vnexpress.net/nhung-dia-diem-hop-lop-ly-tuong-o-ha-noi-2639530.html,https://hanoidep.vn/quan-an-cho-gia-dinh-o-ha-noi/,https://www.tripadvisor.com.vn/Restaurant_Review-g293924-d9557023-Reviews-Quan_An_Ngon-Hanoi.html'
    },
    en: {
      topic: 'Quán Ăn Ngon 34 Phan Đình Phùng Ba Đình',
      question: 'Tell me about Quán Ăn Ngon at 34 Phan Đình Phùng Street, Quán Thánh Ward, Ba Đình District: famous Vietnamese restaurant chain with 300+ dishes from all three regions, refined Asian-style interior, praised by CNN, daily 06:45–22:00.',
      answer:
        'Quán Ăn Ngon is one of Hà Nội\'s most celebrated Vietnamese restaurant chains, with its main branch at 34 Phan Đình Phùng Street, Quán Thánh Ward, Ba Đình District — within the French Quarter area near the Hồ Chí Minh Mausoleum complex and the former Governor\'s Palace. The brand was founded in 2001 at its original 18 Phan Bội Châu address (Hoàn Kiếm, now closed) and has since expanded to 34 Phan Đình Phùng (Ba Đình), 25T2 Hoàng Đạo Thúy (Cầu Giấy), 72 Nguyễn Trãi (Thanh Xuân) and Ngon Phố at Aeon Mall Long Biên. The menu gathers more than 300 dishes from all three regions of Việt Nam — Northern staples like bún riêu cua, bún chả, bún thang, phở and nem rán sit alongside Huế classics and Southern specialities. The Phan Đình Phùng branch has a refined, calm Asian-style interior with private rooms suitable for large family gatherings, open daily 06:45–22:00, hotline 0903 246 963, website ngonhanoi.com.vn. Quán Ăn Ngon has been featured repeatedly by CNN and other international travel publications as a must-try Hà Nội food destination.',
      keywords: 'quan an ngon, 34 phan dinh phung, ba dinh, vietnamese restaurant hanoi, 300 dishes three regions, bun rieu, bun cha, vietnamese restaurant hanoi, CNN vietnam food, hanoi must eat',
      sources:
        'https://dantri.com.vn/du-lich/nha-hang-viet-len-bao-my-1404192479.htm,https://ngoisao.vnexpress.net/nhung-dia-diem-hop-lop-ly-tuong-o-ha-noi-2639530.html,https://hanoidep.vn/quan-an-cho-gia-dinh-o-ha-noi/,https://www.tripadvisor.com.vn/Restaurant_Review-g293924-d9557023-Reviews-Quan_An_Ngon-Hanoi.html'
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
-- V-32.22 -- KB food Pho Tay (French Quarter) Hoan Kiem + Ba Dinh
-- =============================================================
-- V-32.22 = French Quarter comprehensive pass. Phố Tây spans Trang Tien,
-- Ngo Van So, Tong Dan, Hang Tre (Hoan Kiem) + Phan Dinh Phung (Ba Dinh)
-- — the old French colonial administrative and hotel district.
--
-- 6 venues × vi+en = 12 rows:
--  1. La Verticale              (19 Ngo Van So)         Vietnamese-French fine dining, Didier Corlou
--  2. Pizza 4P's Trang Tien     (43 Trang Tien)         Japanese-Vietnamese pizza chain HQ
--  3. Cosa Nostra               (24 Tong Dan)           Italian casual + fried bánh chưng Italian-style
--  4. Highway 4                 (5 Hang Tre)            Vietnamese fusion + Son Tinh liquor
--  5. Sofitel Metropole Le Beaulieu (15 Ngo Quyen)     Hanoi's first & oldest French restaurant (1901)
--  6. Quan An Ngon              (34 Phan Dinh Phung)    300+ Vietnamese dishes, CNN-featured
--
-- Skip (already covered or no French-Quarter cultural anchor):
--   - Madame Hien (15 Chan Cam — also Didier Corlou — fine but listed elsewhere)
--   - Saint-Honore (5 Xuan Dieu, Tay Ho — not French Quarter)
--   - Le Jardin (54 Quang An, Tay Ho — not French Quarter)
--
-- Sources (tier 2, no Wikipedia vi/en for individual restaurants):
--   - pasgo.vn, quananngonhanoi.com, odysseahotels.com, tripexpert
--   - tripday.vn, foody.vn, lifelink.vn, pizza4ps.com
--   - tripi.vn, toplist.vn, vietnammm.com, travelfish.org
--   - exotravel.com, rustycompass.com, highway4.com
--   - toplist.vn (hotels), exotic.vn, hanoireview.vn
--   - dantri.com.vn, ngoisao.vnexpress.net, hanoidep.vn, tripadvisor.com.vn
--
-- Run:
--   docker exec -i vitale_db psql -U postgres -d vitale_db \\
--     -v ON_ERROR_STOP=1 -f /tmp/insert_kb_v022.sql

BEGIN;

DELETE FROM hanoi_knowledge
WHERE category = 'food'
  AND topic IN (
    'La Verticale 19 Ngô Văn Sở Hoàn Kiếm',
    'Pizza 4P’s Tràng Tiền 43 Tràng Tiền Hoàn Kiếm',
    'Cosa Nostra 24 Tông Đản Hoàn Kiếm',
    'Highway 4 5 Hàng Tre Hoàn Kiếm',
    'Sofitel Metropole Le Beaulieu 15 Ngô Quyền Hoàn Kiếm',
    'Quán Ăn Ngon 34 Phan Đình Phùng Ba Đình'
  );

`;

const sql = header + rows.join('\n\n') + '\n\nCOMMIT;\n';

const outPath = path.join(__dirname, 'insert_kb_v022.sql');
fs.writeFileSync(outPath, sql, { encoding: 'utf8' });
console.log(`Wrote ${outPath} (${sql.length} chars, ${rows.length} INSERTs)`);