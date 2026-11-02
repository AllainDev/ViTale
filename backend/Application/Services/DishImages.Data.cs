namespace Application.Services;

// Sinh bởi mm-out/tools/dish_images.py — ảnh Wikimedia Commons, đã soát bằng mắt. Không sửa tay.
public static partial class DishImages
{
    private static readonly Dictionary<string, Image> Images = new()
    {
        ["phở"] = new("/dishes/pho.webp", "Andy Li", "CC0", "https://commons.wikimedia.org/wiki/File:Beef_noodle_soup_(Ph%E1%BB%9F_b%C3%B2)_-_Pho_Hanoi_Authentic_2024-12-01.jpg"),
        ["phở gà"] = new("/dishes/pho-ga.webp", "Nowforever", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Vietnamese_Pho.jpg"),
        ["phở bò"] = new("/dishes/pho-bo.webp", "Phương Huy", "CC0", "https://commons.wikimedia.org/wiki/File:T%C3%B4_ph%E1%BB%9F_b%C3%B2_t%C3%A1i_%E1%BB%9F_Q1_(ph%E1%BB%9F_24)_ng27th4n2024_(1).jpg"),
        ["phở xào"] = new("/dishes/pho-xao.webp", "Codename5281", "CC BY-SA 3.0", "https://commons.wikimedia.org/wiki/File:Ph%E1%BB%9F_x%C3%A0o_b%C3%B2.jpg"),
        ["bún chả"] = new("/dishes/bun-cha.webp", "Phương Huy", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:B%C3%BAn_ch%E1%BA%A3_H%C3%A0_N%E1%BB%99i_(th%C3%A1ng_7_n%C4%83m_2018)_(1).jpg"),
        ["bún riêu"] = new("/dishes/bun-rieu.webp", "Alpha", "CC BY-SA 2.0", "https://commons.wikimedia.org/wiki/File:B%C3%BAn_ri%C3%AAu_cua_n%C6%B0%E1%BB%9Bc.jpg"),
        ["bún bò"] = new("/dishes/bun-bo.webp", "TarnishedPath", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:B%C3%BAn_b%C3%B2_Hu%E1%BA%BF-Feb_2025.jpg"),
        ["bún thang"] = new("/dishes/bun-thang.webp", "Nguyễn Thanh Quang", "CC BY-SA 3.0", "https://commons.wikimedia.org/wiki/File:B%C3%BAn_thang.JPG"),
        ["bún đậu"] = new("/dishes/bun-dau.webp", "Viethavvh", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:B%C3%BAn_%C4%91%E1%BA%ADu_m%E1%BA%AFm_t%C3%B4m,_b%C3%BAn_nem_r%C3%A1n.JPG"),
        ["bún cá"] = new("/dishes/bun-ca.webp", "Phương Huy", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:B%C3%BAn_c%C3%A1_r%C3%B4,_ng14th8n2022_(2).jpg"),
        ["bún ốc"] = new("/dishes/bun-oc.webp", "Rungbachduong", "CC BY-SA 3.0", "https://commons.wikimedia.org/wiki/File:Bun_oc_Hoe_Nhai.JPG"),
        ["bún mọc"] = new("/dishes/bun-moc.webp", "Phương Huy", "Public domain", "https://commons.wikimedia.org/wiki/File:B%C3%BAn_m%E1%BB%8Dc_s%C6%B0%E1%BB%9Dn_non_(th%C3%A1ng_8_n%C4%83m_2018)_(1).jpg"),
        ["miến"] = new("/dishes/mien.webp", "Rungbachduong", "CC BY-SA 3.0", "https://commons.wikimedia.org/wiki/File:Mien_luon_Hang_Dieu.JPG"),
        ["mì"] = new("/dishes/mi.webp", "N509FZ", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Wonton_noodles_at_Yunshan_Caf%C3%A9,_Beijing_Guangdong_Hotel_(20240128125129).jpg"),
        ["bánh mì"] = new("/dishes/banh-mi.webp", "Bahnfrend", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Traditional_Viet_Pork_Sausage_B%C3%A1nh_M%C3%AC,_B%C3%A1nh_M%C3%AC_B%C3%A1nh_M%C3%AC_Westfield_Carousel,_2026_(01).jpg"),
        ["bánh cuốn"] = new("/dishes/banh-cuon.webp", "Casablanca1911", "Public domain", "https://commons.wikimedia.org/wiki/File:B%C3%A1nh_cu%E1%BB%91n_Thanh_Tr%C3%AC.jpg"),
        ["bánh tôm"] = new("/dishes/banh-tom.webp", "Phương Huy", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:L%E1%BB%85_h%E1%BB%99i_%E1%BA%A9m_th%E1%BB%B1c_C%E1%BB%ADa_Vi%E1%BB%87t_th4n2023_%C4%91%E1%BA%B7c_s%E1%BA%A3n_b%C3%A1nh_t%C3%B4m_H%E1%BB%93_T%C3%A2y_(7).jpg"),
        ["bánh đa cua"] = new("/dishes/banh-da-cua.webp", "Phương Huy", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:B%C3%A1nh_%C4%91a_cua_H%E1%BA%A3i_Ph%C3%B2ng_(27.2_(3).jpg"),
        ["bánh xèo"] = new("/dishes/banh-xeo.webp", "Ser Amantio di Nicolao", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:B%C3%A1nh_x%C3%A8o_with_pork_sausage_and_shrimp_served_with_various_garnishes.jpg"),
        ["quà chiều"] = new("/dishes/qua-chieu.webp", "Binh Giang", "Public domain", "https://commons.wikimedia.org/wiki/File:Banh_goi_01.JPG"),
        ["nem rán"] = new("/dishes/nem-ran.webp", "Phương Huy", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Ch%E1%BA%A3_gi%C3%B2_SG_(nem_r%C3%A1n_gi%C3%B2n)_%E1%BB%9F_qu%C3%A1n_b%C3%BAn_ri%C3%AAu_B%C3%A0_Ti_ng26th7n2023_(3).jpg"),
        ["nem cua bể"] = new("/dishes/nem-cua-be.webp", "Phương Huy", "Public domain", "https://commons.wikimedia.org/wiki/File:Nem_cua_b%E1%BB%83_H%C3%A0_N%E1%BB%99i_t%E1%BA%A1i_Nguy%E1%BB%85n_S%C6%A1n,_T%C3%A2n_Ph%C3%BA,_th%C3%A1ng_9_n%C4%83m_2018_(3).jpg"),
        ["nem nướng"] = new("/dishes/nem-nuong.webp", "Letruongan1122", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:M%E1%BA%B9t_nem_n%C6%B0%E1%BB%9Bng_Nha_Trang.jpg"),
        ["nem chua"] = new("/dishes/nem-chua.webp", "Raptors416", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Vietnamese_Nem_Chua_Pic.png"),
        ["nem cuốn"] = new("/dishes/nem-cuon.webp", "N509FZ", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:G%E1%BB%8Fi_cu%E1%BB%91n_at_a_Vietnamese-style_restaurant_in_Beijing_(20180103175625).jpg"),
        ["chả cá"] = new("/dishes/cha-ca.webp", "Phương Huy", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Ch%E1%BA%A3_c%C3%A1_L%C3%A3_V%E1%BB%8Dng_H%C3%A0_N%E1%BB%99i_th%C3%A1ng_2_n%C4%83m_2018_(2).jpg"),
        ["lươn"] = new("/dishes/luon.webp", "Rungbachduong", "CC BY-SA 3.0", "https://commons.wikimedia.org/wiki/File:Mien_luon_Hang_Dieu.JPG"),
        ["xôi"] = new("/dishes/xoi.webp", "Viethavvh", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:X%C3%B4i_x%C3%A9o.jpg"),
        ["lẩu"] = new("/dishes/lau.webp", "Phương Huy", "Public domain", "https://commons.wikimedia.org/wiki/File:L%E1%BA%A9u_h%E1%BA%A3i_s%E1%BA%A3n_t%E1%BA%A1i_Aellmall_n%C4%83m_2016_(4).jpg"),
        ["cháo"] = new("/dishes/chao.webp", "Phương Huy", "Public domain", "https://commons.wikimedia.org/wiki/File:Ch%C3%A1o_h%C3%A0o_Nguy%E1%BB%85n_Nh%E1%BB%AF_L%C3%A3m,_T4_n%C4%83m_2018_(1).jpg"),
        ["cơm"] = new("/dishes/com.webp", "Christopher Crouzet", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:C%C6%A1m_T%E1%BA%A5m,_Da_Nang,_Vietnam.jpg"),
        ["vịt"] = new("/dishes/vit.webp", "Mr Wabu", "CC BY-SA 2.0", "https://commons.wikimedia.org/wiki/File:Peking_duck_by_Mr_Wabu_in_Beijing.jpg"),
        ["cà phê"] = new("/dishes/ca-phe.webp", "하나두리", "CC BY 2.0 kr", "https://commons.wikimedia.org/wiki/File:C%C3%A0_ph%C3%AA_s%E1%BB%AFa_%C4%91%C3%A1_preparation.jpg"),
        ["cà phê trứng"] = new("/dishes/ca-phe-trung.webp", "Baoothersks", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:C%C3%A0_ph%C3%AA_tr%E1%BB%A9ng_(egg_coffee).jpg"),
        ["trà"] = new("/dishes/tra.webp", "Phan Minh Tuấn", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Qu%C3%A1n_tr%C3%A0_%C4%91%C3%A1,_Giang_V%C4%83n_Minh,_H%C3%A0_N%E1%BB%99i_002.JPG"),
        ["trà sữa"] = new("/dishes/tra-sua.webp", "Battlesnake1", "CC0", "https://commons.wikimedia.org/wiki/File:Pearl_Milk_Tea_in_Chun_Shui_Tang.jpg"),
        ["kem"] = new("/dishes/kem.webp", "Phương Huy", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Kem_Tr%C3%A0ng_Ti%E1%BB%81n_H%C3%A0_N%E1%BB%99i_th%C3%A1ng_7_n%C4%83m_2018.jpg"),
        ["chè"] = new("/dishes/che.webp", "Phương Huy", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Ch%C3%A8_h%E1%BA%A1t_sen_%C4%90%C3%B4ng_H%C3%A0_nh%C3%A0_l%C3%A0m_v%C3%A0o_n%C4%83m_2016.jpg"),
        ["bia"] = new("/dishes/bia.webp", "Newone", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:NewOne_-_bia_h%C6%A1i_Ha_Noi_2026.jpg"),
    };
}
