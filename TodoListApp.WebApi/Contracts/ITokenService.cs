namespace TodoListApp.WebApi.Contracts;

using TodoListApp.WebApi.Data;

/// <summary>
/// Interface for JWT token generation service.
/// </summary>
#pragma warning disable CA1515
public interface ITokenService
#pragma warning restore CA1515
{
    /// <summary>
    /// Generates a JWT token for the specified user.
    /// </summary>
    /// <param name="user">The user to generate a token for.</param>
    /// <returns>A JWT token string.</returns>
    string GenerateToken(ApplicationUser user);

    /// <summary>
    /// Gets the token expiration date.
    /// </summary>
    /// <returns>The expiration date and time.</returns>
    DateTime GetTokenExpiration();
}
