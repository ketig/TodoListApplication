namespace TodoListApp.WebApi.Controllers;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using TodoListApp.WebApi.Data;
using TodoListApp.WebApi.Models.DTOs;
using TodoListApp.WebApi.Contracts;

/// <summary>
/// Controller for user authentication operations.
/// </summary>
[Route("api/auth")]
[ApiController]
#pragma warning disable CA1515
public partial class AuthenticationController : ControllerBase
#pragma warning restore CA1515
{
    private readonly UserManager<ApplicationUser> userManager;
    private readonly SignInManager<ApplicationUser> signInManager;
    private readonly ITokenService tokenService;
    private readonly ILogger<AuthenticationController> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthenticationController"/> class.
    /// </summary>
    public AuthenticationController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ITokenService tokenService,
        ILogger<AuthenticationController> logger)
    {
        this.userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
        this.signInManager = signInManager ?? throw new ArgumentNullException(nameof(signInManager));
        this.tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Registers a new user.
    /// </summary>
    /// <param name="request">The registration request.</param>
    /// <returns>A response indicating success or failure.</returns>
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (request == null)
        {
            return this.BadRequest(new { error = "Request body is required." });
        }

        var prepError = this.ValidateRegister(request);
        if (prepError != null)
        {
            return prepError;
        }

        ApplicationUser user = new ApplicationUser
        {
            UserName = request.UserName,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            MemberSince = DateTime.UtcNow,
        };

        IdentityResult result = await this.userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            foreach (IdentityError? error in result.Errors)
            {
                this.ModelState.AddModelError(string.Empty, error.Description);
            }

            Log.UserRegistrationFailed(this.logger, request.Email);
            return this.BadRequest(this.ModelState);
        }

        Log.UserRegisteredSuccessfully(this.logger, user.UserName ?? string.Empty);
        return this.Ok(new { message = "User registered successfully" });
    }

    /// <summary>
    /// Authenticates a user and returns a JWT token.
    /// </summary>
    /// <param name="request">The login request.</param>
    /// <returns>An authentication response with JWT token.</returns>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthenticationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (request == null)
        {
            return this.BadRequest(new { error = "Request body is required." });
        }

        var prepError = this.ValidateLogin(request);
        if (prepError != null)
        {
            return prepError;
        }

        ApplicationUser user = await this.userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            Log.LoginAttemptNonExistentEmail(this.logger, request.Email);
            return this.Unauthorized(new { message = "Invalid email or password" });
        }

        Microsoft.AspNetCore.Identity.SignInResult result = await this.signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            Log.FailedLoginAttempt(this.logger, request.Email);
            return this.Unauthorized(new { message = "Invalid email or password" });
        }

        string token = this.tokenService.GenerateToken(user);
        DateTime expiration = this.tokenService.GetTokenExpiration();

        Log.UserLoggedInSuccessfully(this.logger, user.UserName ?? string.Empty);

        return this.Ok(new AuthenticationResponse
        {
            Token = token,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            UserId = user.Id,
            ExpiresAt = expiration,
        });
    }

    /// <summary>
    /// Gets the current user's profile.
    /// </summary>
    /// <returns>The user profile information.</returns>
    [Authorize]
    [HttpGet("profile")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetProfile()
    {
        string? userId = this.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return this.Unauthorized();
        }

        ApplicationUser user = await this.userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return this.NotFound(new { message = "User not found" });
        }

        return this.Ok(new UserProfileResponse
        {
            UserId = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            PhoneNumber = user.PhoneNumber,
            MemberSince = user.MemberSince,
        });
    }

    /// <summary>
    /// Updates the current user's profile.
    /// </summary>
    /// <param name="request">The update request.</param>
    /// <returns>A response indicating success or failure.</returns>
    [Authorize]
    [HttpPut("profile")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        if (!this.ModelState.IsValid)
        {
            return this.BadRequest(this.ModelState);
        }

        string? userId = this.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return this.Unauthorized();
        }

        ApplicationUser user = await this.userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return this.NotFound(new { message = "User not found" });
        }

        ArgumentNullException.ThrowIfNull(request);

        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.PhoneNumber = request.PhoneNumber;

        IdentityResult result = await this.userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            foreach (IdentityError? error in result.Errors)
            {
                this.ModelState.AddModelError(string.Empty, error.Description);
            }

            return this.BadRequest(this.ModelState);
        }

        Log.UserProfileUpdatedSuccessfully(this.logger, userId);
        return this.Ok(new { message = "Profile updated successfully" });
    }

    private BadRequestObjectResult? ValidateLogin(LoginRequest? request)
    {
        if (!this.ModelState.IsValid)
        {
            return this.BadRequest(this.ModelState);
        }

        ArgumentNullException.ThrowIfNull(request);

        return null;
    }

    private BadRequestObjectResult? ValidateRegister(RegisterRequest? request)
    {
        if (!this.ModelState.IsValid)
        {
            return this.BadRequest(this.ModelState);
        }

        ArgumentNullException.ThrowIfNull(request);

        return null;
    }

    /// <summary>
    /// High-performance logging methods using compiled LoggerMessage delegates.
    /// </summary>
    private static partial class Log
    {
        // Registration Logging

        /// <summary>
        /// Logs successful user registration.
        /// </summary>
        [LoggerMessage(
            EventId = 1001,
            Level = LogLevel.Information,
            Message = "User {UserName} registered successfully")]
        public static partial void UserRegisteredSuccessfully(
            ILogger logger,
            string userName);

        /// <summary>
        /// Logs failed user registration.
        /// </summary>
        [LoggerMessage(
            EventId = 1002,
            Level = LogLevel.Warning,
            Message = "User registration failed for {Email}")]
        public static partial void UserRegistrationFailed(
            ILogger logger,
            string email);

        // Login Logging

        /// <summary>
        /// Logs successful user login.
        /// </summary>
        [LoggerMessage(
            EventId = 2001,
            Level = LogLevel.Information,
            Message = "User {UserName} logged in successfully")]
        public static partial void UserLoggedInSuccessfully(
            ILogger logger,
            string userName);

        /// <summary>
        /// Logs login attempt with non-existent email.
        /// </summary>
        [LoggerMessage(
            EventId = 2002,
            Level = LogLevel.Warning,
            Message = "Login attempt with non-existent email: {Email}")]
        public static partial void LoginAttemptNonExistentEmail(
            ILogger logger,
            string email);

        /// <summary>
        /// Logs failed login attempt.
        /// </summary>
        [LoggerMessage(
            EventId = 2003,
            Level = LogLevel.Warning,
            Message = "Failed login attempt for user: {Email}")]
        public static partial void FailedLoginAttempt(
            ILogger logger,
            string email);

        // Profile Update Logging

        /// <summary>
        /// Logs successful profile update.
        /// </summary>
        [LoggerMessage(
            EventId = 3001,
            Level = LogLevel.Information,
            Message = "User {UserId} updated profile successfully")]
        public static partial void UserProfileUpdatedSuccessfully(
            ILogger logger,
            string userId);
    }
}
