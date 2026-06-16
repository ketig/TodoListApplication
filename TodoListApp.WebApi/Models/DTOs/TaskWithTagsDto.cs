namespace TodoListApp.WebApi.Models.DTOs;

using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Represents a task with its associated tags.
/// </summary>
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed class TaskWithTagsDto
{
    /// <summary>
    /// Gets or sets the task identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the task title.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the task description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the task creation date.
    /// </summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>
    /// Gets or sets the task due date.
    /// </summary>
    public DateTime? DueDate { get; set; }

    /// <summary>
    /// Gets or sets the task status.
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the to-do list identifier.
    /// </summary>
    public int TodoListId { get; set; }

    /// <summary>
    /// Gets or sets the to-do list title.
    /// </summary>
    public string? TodoListTitle { get; set; }

    /// <summary>
    /// Gets or sets the assignee identifier.
    /// </summary>
    public string? AssigneeId { get; set; }

    /// <summary>
    /// Gets or sets the assignee name.
    /// </summary>
    public string? AssigneeName { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the task is overdue.
    /// </summary>
    public bool IsOverdue { get; set; }

    /// <summary>
    /// Gets or sets the list of tags associated with this task.
    /// </summary>
    [SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "DTO requires setter for deserialization and service layer assignment")]
    public Collection<TagDto> Tags { get; set; } = new Collection<TagDto>();
}
