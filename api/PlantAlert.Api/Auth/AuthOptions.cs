using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace PlantAlert.Api.Auth;

public static class Roles
{
    public const string Operator = "Operator";
    public const string Supervisor = "Supervisor";
}

public class AuthUser
{
    public string Role { get; set; } = "";
    public string Password { get; set; } = "";
}

public class AuthOptions
{
    public string Issuer { get; set; } = "PlantAlert";
    public string Audience { get; set; } = "PlantAlert";
    public int TokenMinutes { get; set; } = 60;
    public string SigningKey { get; set; } = "";
    public Dictionary<string, AuthUser> Users { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public SymmetricSecurityKey Key => new(Encoding.UTF8.GetBytes(SigningKey));

    public AuthOptions Validate()
    {
        if (SigningKey.Length < 32)
            throw new InvalidOperationException("Auth:SigningKey must be at least 32 characters.");
        if (Users.Count == 0 || Users.Values.Any(u => string.IsNullOrEmpty(u.Password) || string.IsNullOrEmpty(u.Role)))
            throw new InvalidOperationException("Every Auth:Users entry needs a Role and a Password.");
        return this;
    }
}
