namespace TodoListApp.WebApi.Services;

using System;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TodoListApp.WebApi.Contracts;
using TodoListApp.WebApi.Data;

/// <summary>
/// Service for generating JWT tokens.
/// </summary>
#pragma warning disable CA1515
public partial class TokenService : ITokenService
#pragma warning restore CA1515
{
    private readonly IConfiguration configuration;
    private readonly ILogger<TokenService> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TokenService"/> class.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="logger">The logger instance.</param>
    public TokenService(IConfiguration configuration, ILogger<TokenService> logger)
    {
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public string GenerateToken(ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var secretKey = this.configuration["JwtSettings:SecretKey"]
            ?? throw new InvalidOperationException("JWT SecretKey is not configured.");
        var issuer = this.configuration["JwtSettings:Issuer"];
        var audience = this.configuration["JwtSettings:Audience"];
        var expirationMinutes = int.Parse(this.configuration["JwtSettings:ExpirationInMinutes"] ?? "60", CultureInfo.InvariantCulture);

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName ?? string.Empty),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expirationMinutes),
            signingCredentials: credentials);

        Log.GeneratedJWTTokenForUser(this.logger, user.Id);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <inheritdoc/>
    public DateTime GetTokenExpiration()
    {
        var expirationMinutes = int.Parse(this.configuration["JwtSettings:ExpirationInMinutes"] ?? "60", CultureInfo.InvariantCulture);
        return DateTime.UtcNow.AddMinutes(expirationMinutes);
    }

    private static partial class Log
    {
        [LoggerMessage(
            EventId = 9001,
            Level = LogLevel.Information,
            Message = "Generated JWT token for user {UserId}")]
        public static partial void GeneratedJWTTokenForUser(
            ILogger logger,
            string userId);
    }
}
