namespace TodoListApp.WebApp.Contracts;

using TodoListApp.WebApp.Models;

/// <summary>
/// Service for handling authentication operations.
/// </summary>
#pragma warning disable CA1515
public interface IAuthenticationService
{
    /// <summary>
    /// Registers a new user.
    /// </summary>
    /// <param name="model">The registration model.</param>
    /// <returns>True if registration successful.</returns>
    Task<(bool Success, string? ErrorMessage)> RegisterAsync(RegisterViewModel model);

    /// <summary>
    /// Logs in a user.
    /// </summary>
    /// <param name="model">The login model.</param>
    /// <returns>Authentication response if successful.</returns>
    Task<(bool Success, AuthenticationResponse? Response, string? ErrorMessage)> LoginAsync(LoginViewModel model);

    /// <summary>
    /// Logs out the current user.
    /// </summary>
    Task LogoutAsync();

    /// <summary>
    /// Gets the current user's profile.
    /// </summary>
    /// <returns>User profile if authenticated.</returns>
    Task<UserProfileViewModel?> GetCurrentUserProfileAsync();

    /// <summary>
    /// Updates the current user's profile.
    /// </summary>
    /// <param name="model">The updated profile model.</param>
    /// <returns>True if update successful.</returns>
    Task<(bool Success, string? ErrorMessage)> UpdateProfileAsync(UserProfileViewModel model);

    /// <summary>
    /// Checks if user is authenticated.
    /// </summary>
    /// <returns>True if authenticated.</returns>
    Task<bool> IsAuthenticatedAsync();

    /// <summary>
    /// Gets the current user's ID.
    /// </summary>
    /// <returns>User ID if authenticated.</returns>
    string? GetCurrentUserId();
}
