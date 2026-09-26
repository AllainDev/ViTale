namespace Domain.Entities;

public class AdminUser
{
    public Guid Id { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    protected AdminUser() { }

    /// <summary>Thay hash mật khẩu (dùng khi nâng cấp thuật toán băm — F-034).</summary>
    public void UpgradePasswordHash(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
            throw new ArgumentException("Password hash is required.", nameof(newPasswordHash));
        PasswordHash = newPasswordHash;
    }

    public static AdminUser Create(string username, string passwordHash)
    {
        return new AdminUser
        {
            Id = Guid.CreateVersion7(),
            Username = username,
            PasswordHash = passwordHash,
            CreatedAt = DateTime.UtcNow
        };
    }
}
