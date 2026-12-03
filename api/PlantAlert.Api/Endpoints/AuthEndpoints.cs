using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using PlantAlert.Api.Auth;

namespace PlantAlert.Api.Endpoints;

public record LoginRequest(string? Username, string? Password);

public record LoginResponse(string Token, string Username, string Role, DateTimeOffset ExpiresAt);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("").WithTags("Auth");
        group.MapPost("/api/auth/login", (LoginRequest request, AuthOptions auth, ILogger<Program> logger) =>
        {
            if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
                return Results.BadRequest("Username and password are required.");

            if (!auth.Users.TryGetValue(request.Username, out var user) || !SamePassword(user.Password, request.Password))
            {
                logger.LogWarning("Failed login attempt for {Username}", request.Username);
                return Results.Unauthorized();
            }

            var expires = DateTimeOffset.UtcNow.AddMinutes(auth.TokenMinutes);
            var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = auth.Issuer,
                Audience = auth.Audience,
                Subject = new ClaimsIdentity([new Claim("name", request.Username.ToLowerInvariant()), new Claim("role", user.Role)]),
                Expires = expires.UtcDateTime,
                SigningCredentials = new SigningCredentials(auth.Key, SecurityAlgorithms.HmacSha256)
            });
            return Results.Ok(new LoginResponse(token, request.Username.ToLowerInvariant(), user.Role, expires));
        }).AllowAnonymous();
    }

    private static bool SamePassword(string expected, string actual) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)),
            SHA256.HashData(Encoding.UTF8.GetBytes(actual)));
}
