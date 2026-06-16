namespace TodoListApp.WebApp.Models;

/// <summary>
/// Model representing a task in search results from the Web API.
/// </summary>
#pragma warning disable CA1515
public class TaskSearchWebApiModel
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
    /// Gets or sets the task status (e.g., "Not Started", "In Progress", "Completed").
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the identifier of the user assigned to this task.
    /// </summary>
    public string AssignedToUserId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the identifier of the to-do list this task belongs to.
    /// </summary>
    public int TodoListId { get; set; }

    /// <summary>
    /// Gets or sets the title of the to-do list this task belongs to.
    /// </summary>
    public string TodoListTitle { get; set; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether the task is overdue.
    /// </summary>
    public bool IsOverdue => this.DueDate.HasValue &&
                             this.DueDate.Value < DateTime.Now &&
                             this.Status != "Completed";
}
