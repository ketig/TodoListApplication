namespace TodoListApp.WebApp.Models;

using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// View model for to-do list pages.
/// </summary>
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed class TodoListViewModel
{
    /// <summary>
    /// Gets or sets the ID.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the title.
    /// </summary>
    [Required(ErrorMessage = "Title is required")]
    [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
    [Display(Name = "List Title")]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the task count.
    /// </summary>
    [Display(Name = "Number of Tasks")]
    public int TaskCount { get; set; }

    /// <summary>
    /// Gets or sets the created date.
    /// </summary>
    [Display(Name = "Created On")]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the updated date.
    /// </summary>
    [Display(Name = "Last Updated")]
    public DateTime UpdatedAt { get; set; }
}
