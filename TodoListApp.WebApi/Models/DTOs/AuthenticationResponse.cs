namespace TodoListApp.WebApi.Models.DTOs;

/// <summary>
/// Response model for successful authentication.
/// </summary>
#pragma warning disable CA1515
public class AuthenticationResponse
{
    /// <summary>
    /// Gets or sets the JWT token.
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the username.
    /// </summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the email address.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the user ID.
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the token expiration date.
    /// </summary>
    public DateTime ExpiresAt { get; set; }
}
