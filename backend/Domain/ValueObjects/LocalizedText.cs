namespace Domain.ValueObjects;

/// <summary>Một cặp chuỗi song ngữ Anh/Việt (vd một phụ kiện trong hộp búp bê).</summary>
public sealed record LocalizedText(string En, string Vi);
