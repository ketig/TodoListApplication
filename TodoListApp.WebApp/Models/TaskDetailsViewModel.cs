namespace TodoListApp.WebApp.Models;

using System.Collections.ObjectModel;

/// <summary>
/// View model for task details page.
/// </summary>
#pragma warning disable CA1515
public class TaskDetailsViewModel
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
    /// Gets or sets the date when the task was created.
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
    /// Gets or sets the user ID assigned to this task.
    /// </summary>
    public string? AssignedToUserId { get; set; }

    /// <summary>
    /// Gets or sets the list of tags associated with this task.
    /// </summary>
#pragma warning disable CA2227
    public Collection<TagWebApiModel> Tags { get; set; } = new Collection<TagWebApiModel>();

    /// <summary>
    /// Gets a value indicating whether the task is overdue.
    /// </summary>
    public bool IsOverdue => this.DueDate.HasValue &&
                             this.DueDate.Value < DateTime.Now &&
                             this.Status != "Completed";
}
