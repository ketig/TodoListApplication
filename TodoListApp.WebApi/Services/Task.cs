namespace TodoListApp.WebApi.Services;

using System.Diagnostics.CodeAnalysis;
using TodoListApp.WebApi.Models.Entities;

/// <summary>
/// Data class representing a task used by services.
/// </summary>
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed class Task
{
    /// <summary>
    /// Gets or sets the unique identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the to-do list ID.
    /// </summary>
    public int TodoListId { get; set; }

    /// <summary>
    /// Gets or sets the title.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the due date.
    /// </summary>
    public DateTime? DueDate { get; set; }

    /// <summary>
    /// Gets or sets the status.
    /// </summary>
    public TaskStatus Status { get; set; }

    /// <summary>
    /// Gets or sets the assignee ID.
    /// </summary>
    public string AssigneeId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the created at timestamp.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the updated at timestamp.
    /// </summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Gets a value indicating whether the task is overdue (US10).
    /// </summary>
    public bool IsOverdue => this.DueDate.HasValue &&
                             this.DueDate.Value.Date < DateTime.UtcNow.Date &&
                             this.Status != TaskStatus.Completed;
}
