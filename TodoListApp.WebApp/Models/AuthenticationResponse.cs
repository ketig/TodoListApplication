namespace TodoListApp.WebApp.Models;

/// <summary>
/// Response model from authentication API.
/// </summary>
#pragma warning disable CA1515
public class AuthenticationResponse
{
    /// <summary>
    /// Gets or sets the authentication token.
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the user's username.
    /// </summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the user's email address.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the user's ID.
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the token expiration.
    /// </summary>
    public DateTime ExpiresAt { get; set; }
}
