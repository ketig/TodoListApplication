namespace TodoListApp.WebApi.Models.Entities;

using System.Diagnostics.CodeAnalysis;

[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public enum TaskStatus
{
    NotStarted,
    InProgress,
    Completed,
    Cancelled,
}

/// <summary>
/// Represents a task entity in the database.
/// </summary>
internal sealed class TaskEntity
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsCompleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DueDate { get; set; }

    public TaskStatus Status { get; set; } = TaskStatus.NotStarted;

    /// <summary>
    /// Gets or sets the user ID of the assignee.
    /// </summary>
    public string AssigneeId { get; set; } = string.Empty;

    public int TodoListId { get; set; }

    public TodoListEntity TodoList { get; set; } = null!;

    public ICollection<TaskTagEntity> TaskTags { get; set; } = new List<TaskTagEntity>();

    public ICollection<CommentEntity> Comments { get; set; } = new List<CommentEntity>();
}
