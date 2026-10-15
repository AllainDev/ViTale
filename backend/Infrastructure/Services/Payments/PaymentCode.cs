using System.Security.Cryptography;

namespace Infrastructure.Services.Payments;

/// <summary>V4-14: mã đơn <c>VTL</c> + 8 ký tự (bỏ 0/O/1/I/L dễ nhầm) — nội dung chuyển khoản, invoice_id PayPal, mã hiện cho khách.</summary>
public static class PaymentCode
{
    private const string Alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    public static string New() =>
        "VTL" + string.Create(8, 0, (span, _) =>
        {
            for (var i = 0; i < span.Length; i++) span[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        });
}
