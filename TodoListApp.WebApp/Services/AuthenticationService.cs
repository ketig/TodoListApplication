namespace TodoListApp.WebApp.Services;

using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using TodoListApp.WebApp.Contracts;
using TodoListApp.WebApp.Models;

/// <summary>
/// Service for handling authentication with the API.
/// </summary>
#pragma warning disable CA1515
#pragma warning disable IDE0090
public class AuthenticationService : IAuthenticationService
{
    private const string UserName = "UserName";
    private const string AuthToken = "AuthToken";
    private readonly HttpClient httpClient;
    private readonly IHttpContextAccessor httpContextAccessor;
    private readonly ILogger<AuthenticationService> logger;
    private readonly JsonSerializerOptions jsonSerializerOptions = new JsonSerializerOptions()
    {
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthenticationService"/> class.
    /// </summary>
    /// <param name="httpClient">The HTTP client for API calls.</param>
    /// <param name="httpContextAccessor">The HTTP context accessor.</param>
    /// <param name="logger">The logger instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    public AuthenticationService(
        HttpClient httpClient,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AuthenticationService> logger)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        this.httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Registers a new user.
    /// </summary>
    /// <param name="model">The registration data.</param>
    /// <returns>A tuple indicating success and an optional error message.</returns>
    /// <exception cref="ArgumentNullException">Thrown when model is null.</exception>
    public Task<(bool Success, string? ErrorMessage)> RegisterAsync(RegisterViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return this.RegisterCoreAsync(model);
    }

    /// <summary>
    /// Authenticates a user and stores the authentication token.
    /// </summary>
    /// <param name="model">The login credentials.</param>
    /// <returns>A tuple indicating success, response data, and an optional error message.</returns>
    /// <exception cref="ArgumentNullException">Thrown when model is null.</exception>
    public Task<(bool Success, AuthenticationResponse? Response, string? ErrorMessage)> LoginAsync(LoginViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return this.LoginCoreAsync(model);
    }

    /// <summary>
    /// Logs out the current user by clearing the authentication token.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    public Task LogoutAsync()
    {
        this.httpContextAccessor.HttpContext?.Session.Remove(AuthToken);
        this.httpContextAccessor.HttpContext?.Session.Remove(UserName);
        this.httpContextAccessor.HttpContext?.Session.Remove("Email");

        var userName = this.httpContextAccessor.HttpContext?.Session.GetString(UserName) ?? "Unknown";
        Log.LogoutSuccessful(this.logger, userName);

        return Task.CompletedTask;
    }

    /// <summary>
    /// Gets the current user's profile information.
    /// </summary>
    /// <returns>The user profile or null if not authenticated.</returns>
    public async Task<UserProfileViewModel?> GetCurrentUserProfileAsync()
    {
        try
        {
            var token = this.httpContextAccessor.HttpContext?.Session.GetString(AuthToken);

            if (string.IsNullOrEmpty(token))
            {
                Log.NoAuthToken(this.logger);
                return null;
            }

            this.httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var requestUri = new Uri("api/auth/profile", UriKind.Relative);
            var response = await this.httpClient.GetAsync(requestUri);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var profile = JsonSerializer.Deserialize<UserProfileViewModel>(content, this.jsonSerializerOptions);

                Log.ProfileRetrievalSuccessful(this.logger, profile?.UserName ?? "Unknown");
                return profile;
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Log.ProfileUnauthorized(this.logger);
                this.httpContextAccessor.HttpContext?.Session.Clear();
                return null;
            }

            Log.ProfileRetrievalFailed(this.logger, response.StatusCode);
            return null;
        }
        catch (HttpRequestException ex)
        {
            Log.ProfileHttpError(this.logger, ex);
            return null;
        }
        catch (JsonException ex)
        {
            Log.ProfileJsonError(this.logger, ex);
            return null;
        }
    }

    /// <summary>
    /// Updates the current user's profile information.
    /// </summary>
    /// <param name="model">The updated profile data.</param>
    /// <returns>A tuple indicating success and an optional error message.</returns>
    /// <exception cref="ArgumentNullException">Thrown when model is null.</exception>
    public Task<(bool Success, string? ErrorMessage)> UpdateProfileAsync(UserProfileViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return this.UpdateProfileCoreAsync(model);
    }

    /// <inheritdoc/>
    public Task<bool> IsAuthenticatedAsync()
    {
        var token = this.GetAuthenticationToken();
        return Task.FromResult(!string.IsNullOrEmpty(token));
    }

    /// <inheritdoc/>
    public string? GetCurrentUserId()
    {
        return this.httpContextAccessor.HttpContext?.Session.GetString("UserId");
    }

    private async Task<(bool Success, AuthenticationResponse? Response, string? ErrorMessage)> LoginCoreAsync(LoginViewModel model)
    {
        try
        {
            var json = JsonSerializer.Serialize(model);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var requestUri = new Uri("api/auth/login", UriKind.Relative);
            var response = await this.httpClient.PostAsync(requestUri, content);

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                var authResponse = JsonSerializer.Deserialize<AuthenticationResponse>(responseContent, this.jsonSerializerOptions);

                if (authResponse != null)
                {
                    this.httpContextAccessor.HttpContext?.Session.SetString(AuthToken, authResponse.Token);
                    this.httpContextAccessor.HttpContext?.Session.SetString(UserName, authResponse.UserName);
                    this.httpContextAccessor.HttpContext?.Session.SetString("Email", authResponse.Email);

                    Log.LoginSuccessful(this.logger, authResponse.UserName);
                    return (true, authResponse, null);
                }

                Log.LoginDeserializationFailed(this.logger);
                return (false, null, "Failed to process server response.");
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            Log.LoginFailed(this.logger, response.StatusCode, errorContent);
            return (false, null, response.StatusCode == HttpStatusCode.Unauthorized
                ? "Invalid email or password."
                : $"Login failed: {errorContent}");
        }
        catch (HttpRequestException ex)
        {
            Log.LoginHttpError(this.logger, ex);
            return (false, null, "Unable to connect to the server. Please try again later.");
        }
        catch (JsonException ex)
        {
            Log.LoginJsonError(this.logger, ex);
            return (false, null, "An error occurred while processing your request.");
        }
    }

    private async Task<(bool Success, string? ErrorMessage)> UpdateProfileCoreAsync(UserProfileViewModel model)
    {
        try
        {
            var token = this.httpContextAccessor.HttpContext?.Session.GetString(AuthToken);

            if (string.IsNullOrEmpty(token))
            {
                Log.NoAuthTokenForUpdate(this.logger);
                return (false, "You must be logged in to update your profile.");
            }

            this.httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var json = JsonSerializer.Serialize(model);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var requestUri = new Uri("api/auth/profile", UriKind.Relative);
            var response = await this.httpClient.PutAsync(requestUri, content);

            if (response.IsSuccessStatusCode)
            {
                this.httpContextAccessor.HttpContext?.Session.SetString(UserName, model.UserName);
                this.httpContextAccessor.HttpContext?.Session.SetString("Email", model.Email);

                Log.ProfileUpdateSuccessful(this.logger, model.UserName);
                return (true, null);
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            Log.ProfileUpdateFailed(this.logger, response.StatusCode, errorContent);
            return (false, $"Update failed: {errorContent}");
        }
        catch (HttpRequestException ex)
        {
            Log.ProfileUpdateHttpError(this.logger, ex);
            return (false, "Unable to connect to the server. Please try again later.");
        }
        catch (JsonException ex)
        {
            Log.ProfileUpdateJsonError(this.logger, ex);
            return (false, "An error occurred while processing your request.");
        }
    }

    private async Task<(bool Success, string? ErrorMessage)> RegisterCoreAsync(RegisterViewModel model)
    {
        try
        {
            var json = JsonSerializer.Serialize(model);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var requestUri = new Uri("api/auth/register", UriKind.Relative);
            var response = await this.httpClient.PostAsync(requestUri, content);

            if (response.IsSuccessStatusCode)
            {
                Log.RegistrationSuccessful(this.logger, model.Email);
                return (true, null);
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            Log.RegistrationFailed(this.logger, response.StatusCode, errorContent);
            return (false, $"Registration failed: {errorContent}");
        }
        catch (HttpRequestException ex)
        {
            Log.RegistrationHttpError(this.logger, ex);
            return (false, "Unable to connect to the server. Please try again later.");
        }
        catch (JsonException ex)
        {
            Log.RegistrationJsonError(this.logger, ex);
            return (false, "An error occurred while processing your request.");
        }
    }

    private string? GetAuthenticationToken()
    {
        var context = this.httpContextAccessor.HttpContext;
        if (context != null)
        {
            return context.Session.GetString(AuthToken);
        }

        return null;
    }

    /// <summary>
    /// High-performance logging using LoggerMessage delegates.
    /// </summary>
    private static class Log
    {
        private static readonly Action<ILogger, string, Exception?> RegistrationSuccessfulValue =
            LoggerMessage.Define<string>(
                LogLevel.Information,
                new EventId(1, nameof(RegistrationSuccessful)),
                "User registration successful for email: {Email}");

        private static readonly Action<ILogger, HttpStatusCode, string, Exception?> RegistrationFailedValue =
            LoggerMessage.Define<HttpStatusCode, string>(
                LogLevel.Warning,
                new EventId(2, nameof(RegistrationFailed)),
                "User registration failed with status {StatusCode}: {ErrorContent}");

        private static readonly Action<ILogger, Exception?> RegistrationHttpErrorValue =
            LoggerMessage.Define(
                LogLevel.Error,
                new EventId(3, nameof(RegistrationHttpError)),
                "HTTP error occurred during registration");

        private static readonly Action<ILogger, Exception?> RegistrationJsonErrorValue =
            LoggerMessage.Define(
                LogLevel.Error,
                new EventId(4, nameof(RegistrationJsonError)),
                "JSON serialization error occurred during registration");

        private static readonly Action<ILogger, string, Exception?> LoginSuccessfulValue =
            LoggerMessage.Define<string>(
                LogLevel.Information,
                new EventId(5, nameof(LoginSuccessful)),
                "User login successful for: {UserName}");

        private static readonly Action<ILogger, HttpStatusCode, string, Exception?> LoginFailedValue =
            LoggerMessage.Define<HttpStatusCode, string>(
                LogLevel.Warning,
                new EventId(6, nameof(LoginFailed)),
                "User login failed with status {StatusCode}: {ErrorContent}");

        private static readonly Action<ILogger, Exception?> LoginDeserializationFailedValue =
            LoggerMessage.Define(
                LogLevel.Error,
                new EventId(7, nameof(LoginDeserializationFailed)),
                "Failed to deserialize login response");

        private static readonly Action<ILogger, Exception?> LoginHttpErrorValue =
            LoggerMessage.Define(
                LogLevel.Error,
                new EventId(8, nameof(LoginHttpError)),
                "HTTP error occurred during login");

        private static readonly Action<ILogger, Exception?> LoginJsonErrorValue =
            LoggerMessage.Define(
                LogLevel.Error,
                new EventId(9, nameof(LoginJsonError)),
                "JSON error occurred during login");

        private static readonly Action<ILogger, string, Exception?> LogoutSuccessfulValue =
            LoggerMessage.Define<string>(
                LogLevel.Information,
                new EventId(10, nameof(LogoutSuccessful)),
                "User logout successful for: {UserName}");

        private static readonly Action<ILogger, Exception?> NoAuthTokenValue =
            LoggerMessage.Define(
                LogLevel.Information,
                new EventId(11, nameof(NoAuthToken)),
                "No authentication token found in session");

        private static readonly Action<ILogger, string, Exception?> ProfileRetrievalSuccessfulValue =
            LoggerMessage.Define<string>(
                LogLevel.Information,
                new EventId(12, nameof(ProfileRetrievalSuccessful)),
                "Profile retrieved successfully for: {UserName}");

        private static readonly Action<ILogger, HttpStatusCode, Exception?> ProfileRetrievalFailedValue =
            LoggerMessage.Define<HttpStatusCode>(
                LogLevel.Warning,
                new EventId(13, nameof(ProfileRetrievalFailed)),
                "Profile retrieval failed with status: {StatusCode}");

        private static readonly Action<ILogger, Exception?> ProfileUnauthorizedValue =
            LoggerMessage.Define(
                LogLevel.Warning,
                new EventId(14, nameof(ProfileUnauthorized)),
                "Profile retrieval unauthorized - clearing session");

        private static readonly Action<ILogger, Exception?> ProfileHttpErrorValue =
            LoggerMessage.Define(
                LogLevel.Error,
                new EventId(15, nameof(ProfileHttpError)),
                "HTTP error occurred during profile retrieval");

        private static readonly Action<ILogger, Exception?> ProfileJsonErrorValue =
            LoggerMessage.Define(
                LogLevel.Error,
                new EventId(16, nameof(ProfileJsonError)),
                "JSON error occurred during profile retrieval");

        private static readonly Action<ILogger, Exception?> NoAuthTokenForUpdateValue =
            LoggerMessage.Define(
                LogLevel.Warning,
                new EventId(17, nameof(NoAuthTokenForUpdate)),
                "No authentication token found for profile update");

        private static readonly Action<ILogger, string, Exception?> ProfileUpdateSuccessfulValue =
            LoggerMessage.Define<string>(
                LogLevel.Information,
                new EventId(18, nameof(ProfileUpdateSuccessful)),
                "Profile updated successfully for: {UserName}");

        private static readonly Action<ILogger, HttpStatusCode, string, Exception?> ProfileUpdateFailedValue =
            LoggerMessage.Define<HttpStatusCode, string>(
                LogLevel.Warning,
                new EventId(19, nameof(ProfileUpdateFailed)),
                "Profile update failed with status {StatusCode}: {ErrorContent}");

        private static readonly Action<ILogger, Exception?> ProfileUpdateHttpErrorValue =
            LoggerMessage.Define(
                LogLevel.Error,
                new EventId(20, nameof(ProfileUpdateHttpError)),
                "HTTP error occurred during profile update");

        private static readonly Action<ILogger, Exception?> ProfileUpdateJsonErrorValue =
            LoggerMessage.Define(
                LogLevel.Error,
                new EventId(21, nameof(ProfileUpdateJsonError)),
                "JSON error occurred during profile update");

        public static void RegistrationSuccessful(ILogger logger, string email) =>
            RegistrationSuccessfulValue(logger, email, null);

        public static void RegistrationFailed(ILogger logger, HttpStatusCode statusCode, string errorContent) =>
            RegistrationFailedValue(logger, statusCode, errorContent, null);

        public static void RegistrationHttpError(ILogger logger, Exception ex) =>
            RegistrationHttpErrorValue(logger, ex);

        public static void RegistrationJsonError(ILogger logger, Exception ex) =>
            RegistrationJsonErrorValue(logger, ex);

        public static void LoginSuccessful(ILogger logger, string userName) =>
            LoginSuccessfulValue(logger, userName, null);

        public static void LoginFailed(ILogger logger, HttpStatusCode statusCode, string errorContent) =>
            LoginFailedValue(logger, statusCode, errorContent, null);

        public static void LoginDeserializationFailed(ILogger logger) =>
            LoginDeserializationFailedValue(logger, null);

        public static void LoginHttpError(ILogger logger, Exception ex) =>
            LoginHttpErrorValue(logger, ex);

        public static void LoginJsonError(ILogger logger, Exception ex) =>
            LoginJsonErrorValue(logger, ex);

        public static void LogoutSuccessful(ILogger logger, string userName) =>
            LogoutSuccessfulValue(logger, userName, null);

        public static void NoAuthToken(ILogger logger) =>
            NoAuthTokenValue(logger, null);

        public static void ProfileRetrievalSuccessful(ILogger logger, string userName) =>
            ProfileRetrievalSuccessfulValue(logger, userName, null);

        public static void ProfileRetrievalFailed(ILogger logger, HttpStatusCode statusCode) =>
            ProfileRetrievalFailedValue(logger, statusCode, null);

        public static void ProfileUnauthorized(ILogger logger) =>
            ProfileUnauthorizedValue(logger, null);

        public static void ProfileHttpError(ILogger logger, Exception ex) =>
            ProfileHttpErrorValue(logger, ex);

        public static void ProfileJsonError(ILogger logger, Exception ex) =>
            ProfileJsonErrorValue(logger, ex);

        public static void NoAuthTokenForUpdate(ILogger logger) =>
            NoAuthTokenForUpdateValue(logger, null);

        public static void ProfileUpdateSuccessful(ILogger logger, string userName) =>
            ProfileUpdateSuccessfulValue(logger, userName, null);

        public static void ProfileUpdateFailed(ILogger logger, HttpStatusCode statusCode, string errorContent) =>
            ProfileUpdateFailedValue(logger, statusCode, errorContent, null);

        public static void ProfileUpdateHttpError(ILogger logger, Exception ex) =>
            ProfileUpdateHttpErrorValue(logger, ex);

        public static void ProfileUpdateJsonError(ILogger logger, Exception ex) =>
            ProfileUpdateJsonErrorValue(logger, ex);
    }
}
