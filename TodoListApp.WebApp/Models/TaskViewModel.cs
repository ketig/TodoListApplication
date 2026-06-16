namespace TodoListApp.WebApp.Models;

using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// View model for task pages.
/// </summary>
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]

public sealed class TaskViewModel
{
    /// <summary>
    /// Gets or sets the ID.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the to-do list ID.
    /// </summary>
    public int TodoListId { get; set; }

    /// <summary>
    /// Gets or sets the to-do list title.
    /// </summary>
    [Display(Name = "List")]
    public string? TodoListTitle { get; set; }

    /// <summary>
    /// Gets or sets the title.
    /// </summary>
    [Required(ErrorMessage = "Title is required")]
    [StringLength(500, ErrorMessage = "Title cannot exceed 500 characters")]
    [Display(Name = "Task Title")]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the due date.
    /// </summary>
    [Display(Name = "Due Date")]
    [DataType(DataType.Date)]
    public DateTime? DueDate { get; set; }

    /// <summary>
    /// Gets or sets the status.
    /// </summary>
    [Display(Name = "Status")]
    public string Status { get; set; } = "NotStarted";

    /// <summary>
    /// Gets or sets a value indicating whether the task is overdue.
    /// </summary>
    public bool IsOverdue { get; set; }

    /// <summary>
    /// Gets or sets the created date.
    /// </summary>
    [Display(Name = "Created")]
    public DateTime CreatedDate { get; set; }

    /// <summary>
    /// Gets or sets the list of tags associated with this task.
    /// </summary>
#pragma warning disable CA2227
    public Collection<TagWebApiModel> Tags { get; set; } = new Collection<TagWebApiModel>();
}
