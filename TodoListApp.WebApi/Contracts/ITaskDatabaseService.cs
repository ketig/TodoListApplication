namespace TodoListApp.WebApi.Contracts;

using TodoListApp.WebApi.Services;
using System.Diagnostics.CodeAnalysis;
using TodoListApp.WebApi.Models.Entities;

/// <summary>
/// Service interface for managing tasks in the database.
/// </summary>
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public interface ITaskDatabaseService
{
    /// <summary>
    /// Gets a paginated list of tasks for a specific to-do list (US05).
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <param name="userId">The user ID requesting the tasks.</param>
    /// <param name="pageNumber">The page number (1-based).</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>A list of tasks with pagination metadata.</returns>
    Task<(List<Task> Tasks, int TotalCount)> GetTasksAsync(
        int todoListId,
        string userId,
        int pageNumber = 1,
        int pageSize = 10);

    /// <summary>
    /// Gets a specific task by ID (US06).
    /// </summary>
    /// <param name="taskId">The task ID.</param>
    /// <param name="userId">The user ID requesting the task.</param>
    /// <returns>The task, or null if not found or unauthorized.</returns>
    Task<Task?> GetTaskByIdAsync(int taskId, string userId);

    /// <summary>
    /// Creates a new task (US07).
    /// When a task is created, it is assigned to the user who created it.
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <param name="title">The task title.</param>
    /// <param name="description">The task description.</param>
    /// <param name="dueDate">The task due date.</param>
    /// <param name="userId">The user ID creating the task (becomes assignee).</param>
    /// <returns>The created task.</returns>
    Task<Task> CreateTaskAsync(
        int todoListId,
        string title,
        string? description,
        DateTime? dueDate,
        string userId);

    /// <summary>
    /// Updates an existing task (US09).
    /// </summary>
    /// <param name="taskId">The task ID.</param>
    /// <param name="title">The updated title.</param>
    /// <param name="description">The updated description.</param>
    /// <param name="dueDate">The updated due date.</param>
    /// <param name="status">The updated status.</param>
    /// <param name="assigneeId">The updated assignee ID.</param>
    /// <param name="userId">The user ID requesting the update.</param>
    /// <returns>True if updated successfully, false otherwise.</returns>
    Task<bool> UpdateTaskAsync(
        int taskId,
        string title,
        string? description,
        DateTime? dueDate,
        TaskStatus status,
        string? assigneeId,
        string userId);

    /// <summary>
    /// Deletes a task (US08).
    /// </summary>
    /// <param name="taskId">The task ID.</param>
    /// <param name="userId">The user ID requesting the deletion.</param>
    /// <returns>True if deleted successfully, false otherwise.</returns>
    Task<bool> DeleteTaskAsync(int taskId, string userId);

    /// <summary>
    /// Checks if a user has access to a task's to-do list.
    /// </summary>
    /// <param name="taskId">The task ID.</param>
    /// <param name="userId">The user ID.</param>
    /// <returns>True if the user has access, false otherwise.</returns>
    Task<bool> HasAccessToTaskAsync(int taskId, string userId);
}
