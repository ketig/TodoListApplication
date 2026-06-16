namespace TodoListApp.WebApp.Controllers;

using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApp.Contracts;
using TodoListApp.WebApp.Models;

/// <summary>
/// Controller for user account management.
/// </summary>
#pragma warning disable CA1515
public partial class AccountController : Controller
{
    private const string SuccessMessage = "SuccessMessage";
    private readonly IAuthenticationService authService;
    private readonly ILogger<AccountController> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AccountController"/> class.
    /// </summary>
    public AccountController(
        IAuthenticationService authService,
        ILogger<AccountController> logger)
    {
        this.authService = authService ?? throw new ArgumentNullException(nameof(authService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// GET: /Account/Register.
    /// </summary>
    [HttpGet]
    public IActionResult Register()
    {
        return this.View();
    }

    /// <summary>
    /// POST: /Account/Register.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View(model);
        }

        var (success, errorMessage) = await this.authService.RegisterAsync(model);

        if (success)
        {
            Log.UserRegistered(this.logger);
            this.TempData[SuccessMessage] = "Registration successful! Please log in.";
            return this.RedirectToAction(nameof(this.Login));
        }

        Log.RegistrationFailed(this.logger, errorMessage);
        this.ModelState.AddModelError(string.Empty, errorMessage ?? "Registration failed.");
        return this.View(model);
    }

    /// <summary>
    /// GET: /Account/Login.
    /// </summary>
    [HttpGet]
#pragma warning disable CA1054
    public IActionResult Login(string? returnUrl = null)
    {
        Uri? returnUri = null;
        if (!string.IsNullOrEmpty(returnUrl) && Uri.TryCreate(returnUrl, UriKind.RelativeOrAbsolute, out var uri))
        {
            returnUri = uri;
        }

        this.ViewData["ReturnUrl"] = returnUri?.ToString();
        return this.View();
    }
#pragma warning restore CA1054

    /// <summary>
    /// POST: /Account/Login.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
#pragma warning disable CA1054
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        Uri? returnUri = null;
        if (!string.IsNullOrEmpty(returnUrl) && Uri.TryCreate(returnUrl, UriKind.RelativeOrAbsolute, out var uri))
        {
            returnUri = uri;
        }

        this.ViewData["ReturnUrl"] = returnUri?.ToString();

        if (!this.ModelState.IsValid)
        {
            return this.View(model);
        }

        var (success, response, errorMessage) = await this.authService.LoginAsync(model);

        if (success)
        {
            this.TempData[SuccessMessage] = $"Welcome back, {response?.UserName}!";

            if (!string.IsNullOrEmpty(returnUrl) && this.Url.IsLocalUrl(returnUrl))
            {
                return this.Redirect(returnUrl);
            }

            return this.RedirectToAction("Index", "Home");
        }

        Log.LoginFailed(this.logger, errorMessage);
        this.ModelState.AddModelError(string.Empty, errorMessage ?? "Login failed.");
        return this.View(model);
    }
#pragma warning restore CA1054

    /// <summary>
    /// POST: /Account/Logout.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await this.authService.LogoutAsync();
        Log.UserLoggedOut(this.logger);
        this.TempData[SuccessMessage] = "You have been logged out.";
        return this.RedirectToAction("Index", "Home");
    }

    /// <summary>
    /// GET: /Account/Profile.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var profile = await this.authService.GetCurrentUserProfileAsync();

        if (profile == null)
        {
            this.TempData["ErrorMessage"] = "You must be logged in to view your profile.";
            return this.RedirectToAction(nameof(this.Login));
        }

        return this.View(profile);
    }

    /// <summary>
    /// GET: /Account/Edit.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var profile = await this.authService.GetCurrentUserProfileAsync();

        if (profile == null)
        {
            this.TempData["ErrorMessage"] = "You must be logged in to edit your profile.";
            return this.RedirectToAction(nameof(this.Login));
        }

        return this.View(profile);
    }

    /// <summary>
    /// POST: /Account/Edit.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserProfileViewModel model)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View(model);
        }

        var (success, errorMessage) = await this.authService.UpdateProfileAsync(model);

        if (success)
        {
            Log.ProfileUpdated(this.logger);
            this.TempData[SuccessMessage] = "Profile updated successfully!";
            return this.RedirectToAction(nameof(this.Profile));
        }

        Log.ProfileUpdateFailed(this.logger, errorMessage);
        this.ModelState.AddModelError(string.Empty, errorMessage ?? "Update failed.");
        return this.View(model);
    }

    private static partial class Log
    {
        [LoggerMessage(EventId = 5000, Level = LogLevel.Information, Message = "User registered successfully.")]
        public static partial void UserRegistered(ILogger logger);

        [LoggerMessage(EventId = 5001, Level = LogLevel.Warning, Message = "Registration failed: {Error}")]
        public static partial void RegistrationFailed(ILogger logger, string? error);

        [LoggerMessage(EventId = 5002, Level = LogLevel.Information, Message = "User {UserName} logged in.")]
        public static partial void UserLoggedIn(ILogger logger, string? userName);

        [LoggerMessage(EventId = 5003, Level = LogLevel.Warning, Message = "Login failed: {Error}")]
        public static partial void LoginFailed(ILogger logger, string? error);

        [LoggerMessage(EventId = 5004, Level = LogLevel.Information, Message = "User logged out.")]
        public static partial void UserLoggedOut(ILogger logger);

        [LoggerMessage(EventId = 5005, Level = LogLevel.Information, Message = "User profile updated successfully.")]
        public static partial void ProfileUpdated(ILogger logger);

        [LoggerMessage(EventId = 5006, Level = LogLevel.Warning, Message = "Profile update failed: {Error}")]
        public static partial void ProfileUpdateFailed(ILogger logger, string? error);
    }
}
