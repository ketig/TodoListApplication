namespace TodoListApp.WebApi.Contracts;

using TodoListApp.WebApi.Services;
using System.Diagnostics.CodeAnalysis;
using TodoListApp.WebApi.Models.Entities;

/// <summary>
/// Service interface for managing assigned tasks.
/// </summary>
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public interface IAssignedTaskService
{
    /// <summary>
    /// Gets a paginated list of tasks assigned to a specific user (US11).
    /// Supports filtering by status (US12) and sorting (US13).
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <param name="statusFilter">Optional status filter (US12). If null, shows active tasks by default.</param>
    /// <param name="sortBy">Sort field: "title", "duedate", or null for default.</param>
    /// <param name="sortOrder">Sort order: "asc" or "desc".</param>
    /// <param name="pageNumber">The page number (1-based).</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>A list of assigned tasks with pagination metadata.</returns>
    Task<(List<Task> Tasks, int TotalCount)> GetAssignedTasksAsync(
        string userId,
        TaskStatus? statusFilter = null,
        string? sortBy = null,
        string sortOrder = "asc",
        int pageNumber = 1,
        int pageSize = 10);

    /// <summary>
    /// Updates the status of a task (US14).
    /// </summary>
    /// <param name="taskId">The task ID.</param>
    /// <param name="newStatus">The new status.</param>
    /// <param name="userId">The user ID requesting the update.</param>
    /// <returns>The updated task, or null if not found or unauthorized.</returns>
    Task<Task?> UpdateTaskStatusAsync(int taskId, TaskStatus newStatus, string userId);
}
