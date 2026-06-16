namespace TodoListApp.WebApi.Models.DTOs;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Request model for updating user profile.
/// </summary>
#pragma warning disable CA1515
public class UpdateProfileRequest
{
    /// <summary>
    /// Gets or sets the first name.
    /// </summary>
    [StringLength(50)]
    public string? FirstName { get; set; }

    /// <summary>
    /// Gets or sets the last name.
    /// </summary>
    [StringLength(50)]
    public string? LastName { get; set; }

    /// <summary>
    /// Gets or sets the phone number.
    /// </summary>
    [Phone]
    public string? PhoneNumber { get; set; }
}
