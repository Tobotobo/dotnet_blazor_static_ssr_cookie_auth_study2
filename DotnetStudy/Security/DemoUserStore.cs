using Microsoft.AspNetCore.Identity;

namespace DotnetStudy.Security;

public sealed class DemoUserStore
{
    private readonly PasswordHasher<DemoUser> _passwordHasher =
        new();

    private readonly DemoUser _user;

    public DemoUserStore()
    {
        _user = new DemoUser
        {
            Id = "user-001",
            UserName = "admin",
            DisplayName = "管理者",
            Role = "Admin"
        };

        // デモ用パスワードです。
        _user.PasswordHash = _passwordHasher.HashPassword(
            _user,
            "admin");
    }

    public DemoUser? Validate(
        string userName,
        string password)
    {
        if (!string.Equals(
                userName,
                _user.UserName,
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var result = _passwordHasher.VerifyHashedPassword(
            _user,
            _user.PasswordHash,
            password);

        return result == PasswordVerificationResult.Failed
            ? null
            : _user;
    }
}

public sealed class DemoUser
{
    public required string Id { get; init; }

    public required string UserName { get; init; }

    public required string DisplayName { get; init; }

    public required string Role { get; init; }

    public string PasswordHash { get; set; } = "";
}