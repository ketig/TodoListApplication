namespace TodoListApp.WebApi.Models.DTOs;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Request model for user login.
/// </summary>
#pragma warning disable CA1515
public class LoginRequest
{
    /// <summary>
    /// Gets or sets the email address.
    /// </summary>
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the password.
    /// </summary>
    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;
}
