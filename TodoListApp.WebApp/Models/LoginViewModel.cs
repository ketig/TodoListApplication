namespace TodoListApp.WebApp.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// View model for user login.
/// </summary>
#pragma warning disable CA1515
public class LoginViewModel
{
    /// <summary>
    /// Gets or sets the email address.
    /// </summary>
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email address.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the password.
    /// </summary>
    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether to remember the user.
    /// </summary>
    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }
}
