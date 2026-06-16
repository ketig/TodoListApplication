namespace TodoListApp.WebApp.Controllers;

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApp.Contracts;
using TodoListApp.WebApp.Models;

/// <summary>
/// Controller for managing assigned tasks.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Class is instantiated by ASP.NET Core dependency injection")]
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed partial class AssignedTasksController : Controller
{
    private readonly ITodoListWebApiService apiService;
    private readonly ILogger<AssignedTasksController> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AssignedTasksController"/> class.
    /// </summary>
    /// <param name="apiService">The API service.</param>
    /// <param name="logger">The logger.</param>
    public AssignedTasksController(ITodoListWebApiService apiService, ILogger<AssignedTasksController> logger)
    {
        this.apiService = apiService ?? throw new ArgumentNullException(nameof(apiService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Displays tasks assigned to the current user.
    /// Supports filtering by status (default: active tasks).
    /// Supports sorting by title or due date.
    /// </summary>
    /// <param name="status">Status filter: NotStarted, InProgress, Completed, or all.</param>
    /// <param name="sortBy">Sort field: title or duedate.</param>
    /// <param name="sortOrder">Sort order: asc or desc.</param>
    /// <returns>The index view with assigned tasks.</returns>
    [HttpGet]
    public async Task<IActionResult> Index(string? status = null, string? sortBy = null, string sortOrder = "asc")
    {
        try
        {
            // Default to active tasks (null means active in API)
            var tasks = await this.apiService.GetAssignedTasksAsync(status, sortBy, sortOrder);

            var viewModel = new AssignedTasksViewModel
            {
                Tasks = tasks.Select(t => new TaskViewModel
                {
                    Id = t.Id,
                    TodoListId = t.TodoListId,
                    Title = t.Title,
                    Description = t.Description,
                    DueDate = t.DueDate,
                    Status = t.Status,
                    IsOverdue = t.IsOverdue,
                    CreatedDate = t.CreatedDate,
                }).ToList(),
                StatusFilter = status,
                SortBy = sortBy,
                SortOrder = sortOrder,
            };

            return this.View(viewModel);
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorLoadingAssignedTasks(this.logger, ex);
            this.TempData["ErrorMessage"] = "Unable to connect to the API.";
            return this.View(new AssignedTasksViewModel());
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutLoadingAssignedTasks(this.logger, ex);
            this.TempData["ErrorMessage"] = "Request timed out. Please try again.";
            return this.View(new AssignedTasksViewModel());
        }
        catch
        {
            Log.UnexpectedErrorLoadingAssignedTasks(this.logger);
            throw;
        }
    }

    /// <summary>
    /// Updates the status of a task from the assigned tasks list.
    /// Allows changing task status without going to the task details page.
    /// </summary>
    /// <param name="taskId">The task ID.</param>
    /// <param name="newStatus">The new status.</param>
    /// <param name="returnStatus">The status filter to return to.</param>
    /// <param name="returnSortBy">The sort field to return to.</param>
    /// <param name="returnSortOrder">The sort order to return to.</param>
    /// <returns>Redirects to index with the same filters.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        int taskId,
        string newStatus,
        string? returnStatus = null,
        string? returnSortBy = null,
        string returnSortOrder = "asc")
    {
        try
        {
            var updatedTask = await this.apiService.UpdateTaskStatusAsync(taskId, newStatus);

            if (updatedTask != null)
            {
                this.TempData["SuccessMessage"] = $"Task status updated to {newStatus}!";
            }
            else
            {
                this.TempData["ErrorMessage"] = "Failed to update task status.";
            }

            return this.RedirectToAction(
                nameof(this.Index),
                new { status = returnStatus, sortBy = returnSortBy, sortOrder = returnSortOrder });
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorUpdatingTaskStatus(this.logger, ex, taskId);
            this.TempData["ErrorMessage"] = "Unable to connect to the API.";
            return this.RedirectToAction(nameof(this.Index));
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutUpdatingTaskStatus(this.logger, ex, taskId);
            this.TempData["ErrorMessage"] = "Request timed out. Please try again.";
            return this.RedirectToAction(nameof(this.Index));
        }
        catch
        {
            Log.UnexpectedErrorUpdatingTaskStatus(this.logger, taskId);
            throw;
        }
    }

    /// <summary>
    /// High-performance logging methods using LoggerMessage delegates.
    /// </summary>
    private static partial class Log
    {
        [LoggerMessage(
            EventId = 6001,
            Level = LogLevel.Error,
            Message = "HTTP error loading assigned tasks")]
        public static partial void HttpErrorLoadingAssignedTasks(
            ILogger logger,
            Exception ex);

        [LoggerMessage(
            EventId = 6002,
            Level = LogLevel.Error,
            Message = "Request timeout loading assigned tasks")]
        public static partial void TimeoutLoadingAssignedTasks(
            ILogger logger,
            Exception ex);

        [LoggerMessage(
            EventId = 6003,
            Level = LogLevel.Error,
            Message = "Unexpected error loading assigned tasks")]
        public static partial void UnexpectedErrorLoadingAssignedTasks(
            ILogger logger);

        [LoggerMessage(
            EventId = 6004,
            Level = LogLevel.Error,
            Message = "HTTP error updating task {TaskId} status")]
        public static partial void HttpErrorUpdatingTaskStatus(
            ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 6005,
            Level = LogLevel.Error,
            Message = "Request timeout updating task {TaskId} status")]
        public static partial void TimeoutUpdatingTaskStatus(
            ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 6006,
            Level = LogLevel.Error,
            Message = "Unexpected error updating task {TaskId} status")]
        public static partial void UnexpectedErrorUpdatingTaskStatus(
            ILogger logger,
            int taskId);
    }
}
