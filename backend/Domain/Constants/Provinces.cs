namespace Domain.Constants;

/// <summary>
/// V3-18 (E5): 34 tỉnh/thành sau sáp nhập 2025 — mã trùng <c>frontend/src/data/vnMap34.json</c> (<c>id</c>),
/// thứ tự Bắc → Nam như bản đồ. "Khu vực" trong admin = đúng danh sách này.
/// </summary>
public static class Provinces
{
    public sealed record Province(string Code, string NameVi, string NameEn);

    public static readonly IReadOnlyList<Province> All =
    [
        new("TQ", "Tuyên Quang", "Tuyen Quang"),
        new("CB", "Cao Bằng", "Cao Bang"),
        new("LC", "Lai Châu", "Lai Chau"),
        new("LCAI", "Lào Cai", "Lao Cai"),
        new("TN", "Thái Nguyên", "Thai Nguyen"),
        new("DB", "Điện Biên", "Dien Bien"),
        new("LS", "Lạng Sơn", "Lang Son"),
        new("SL", "Sơn La", "Son La"),
        new("PT", "Phú Thọ", "Phu Tho"),
        new("BN", "Bắc Ninh", "Bac Ninh"),
        new("QN", "Quảng Ninh", "Quang Ninh"),
        new("HN", "Hà Nội", "Hanoi"),
        new("HP", "Hải Phòng", "Hai Phong"),
        new("HY", "Hưng Yên", "Hung Yen"),
        new("NB", "Ninh Bình", "Ninh Binh"),
        new("TH", "Thanh Hóa", "Thanh Hoa"),
        new("NA", "Nghệ An", "Nghe An"),
        new("HT", "Hà Tĩnh", "Ha Tinh"),
        new("QT", "Quảng Trị", "Quang Tri"),
        new("HUE", "Huế", "Hue"),
        new("DN", "Đà Nẵng", "Da Nang"),
        new("QNG", "Quảng Ngãi", "Quang Ngai"),
        new("GL", "Gia Lai", "Gia Lai"),
        new("DL", "Đắk Lắk", "Dak Lak"),
        new("KH", "Khánh Hòa", "Khanh Hoa"),
        new("LD", "Lâm Đồng", "Lam Dong"),
        new("DNI", "Đồng Nai", "Dong Nai"),
        new("TNI", "Tây Ninh", "Tay Ninh"),
        new("HCM", "Hồ Chí Minh", "Ho Chi Minh City"),
        new("DT", "Đồng Tháp", "Dong Thap"),
        new("AG", "An Giang", "An Giang"),
        new("VL", "Vĩnh Long", "Vinh Long"),
        new("CT", "Cần Thơ", "Can Tho"),
        new("CM", "Cà Mau", "Ca Mau"),
    ];

    public static Province? Find(string? code) =>
        All.FirstOrDefault(p => string.Equals(p.Code, code, StringComparison.OrdinalIgnoreCase));
}
