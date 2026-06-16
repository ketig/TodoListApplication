namespace TodoListApp.WebApi.Data;

using Microsoft.AspNetCore.Identity;

/// <summary>
/// Represents an application user with extended properties.
/// </summary>
#pragma warning disable CA1515
public class ApplicationUser : IdentityUser
#pragma warning restore CA1515
{
    /// <summary>
    /// Gets or sets the user's first name.
    /// </summary>
    public string? FirstName { get; set; }

    /// <summary>
    /// Gets or sets the user's last name.
    /// </summary>
    public string? LastName { get; set; }

    /// <summary>
    /// Gets or sets the date when the user registered.
    /// </summary>
    public DateTime MemberSince { get; set; } = DateTime.UtcNow;
}
