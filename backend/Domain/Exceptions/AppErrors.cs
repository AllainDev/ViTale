namespace Domain.Exceptions;

/// <summary>Danh sách mã lỗi theo <c>01-CONTRACTS.md</c> (V3-10 E5 bổ sung).</summary>
public static class AppErrors
{
    public const string DestinationIncomplete = "DESTINATION_INCOMPLETE";
    public const string ImageTooLarge = "IMAGE_TOO_LARGE";
    public const string ImageInvalid = "IMAGE_INVALID";
    public const string ImageVerifyFailed = "IMAGE_VERIFY_FAILED";
    public const string RadiusOutOfRange = "RADIUS_OUT_OF_RANGE";
    public const string CoordinatesOutOfRange = "COORDINATES_OUT_OF_RANGE";
}
