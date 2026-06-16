namespace TodoListApp.WebApi.Controllers;

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Contracts;
using TodoListApp.WebApi.Models;
using TodoListApp.WebApi.Models.DTOs;
using TodoListApp.WebApi.Models.Entities;
using TodoListApp.WebApi.Services;

/// <summary>
/// Controller for managing assigned tasks.
/// </summary>
[Route("api/assigned-tasks")]
[ApiController]
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed partial class AssignedTasksController : BaseApiController
{
    private readonly IAssignedTaskService assignedTaskService;
    private readonly ILogger<AssignedTasksController> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AssignedTasksController"/> class.
    /// </summary>
    /// <param name="assignedTaskService">The assigned task service.</param>
    /// <param name="logger">The logger.</param>
    public AssignedTasksController(
        IAssignedTaskService assignedTaskService,
        ILogger<AssignedTasksController> logger)
    {
        this.assignedTaskService = assignedTaskService ?? throw new ArgumentNullException(nameof(assignedTaskService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets a list of tasks assigned to the current user.
    /// Supports filtering by status (default: active tasks only).
    /// Supports sorting by title or due date.
    /// </summary>
    /// <param name="status">Optional status filter: NotStarted, InProgress, Completed, or 'all' for all statuses.</param>
    /// <param name="sortBy">Sort field: 'title' or 'duedate' (default: status, then duedate).</param>
    /// <param name="sortOrder">Sort order: 'asc' or 'desc' (default: asc).</param>
    /// <param name="pageNumber">The page number (default: 1).</param>
    /// <param name="pageSize">The page size (default: 10, max: 100).</param>
    /// <returns>A paginated list of assigned tasks.</returns>
    /// <response code="200">Returns the list of assigned tasks.</response>
    /// <response code="400">Invalid parameters.</response>
    /// <response code="500">Internal server error.</response>
    [HttpGet]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<object>> GetAssignedTasksAsync(
    [FromQuery] string? status = null,
    [FromQuery] string? sortBy = null,
    [FromQuery] string sortOrder = "asc",
    [FromQuery] int pageNumber = 1,
    [FromQuery] int pageSize = 10)
    {
        ActionResult<object>? prepError = this.ValidateAndPrepareGetAssignedTasks(
                                                        status,
                                                        sortBy,
                                                        sortOrder,
                                                        pageNumber,
                                                        pageSize,
                                                        out GetAssignedTasksPreparationResult? prepResult);

        if (prepError != null)
        {
            return prepError;
        }

        (string? userId, TaskStatus? statusFilter, string? normalizedSortBy) = prepResult!;

        try
        {
            (List<Task>? tasks, int totalCount) = await this.assignedTaskService.GetAssignedTasksAsync(
                userId!,
                statusFilter,
                normalizedSortBy,
                sortOrder,
                pageNumber,
                pageSize);

            List<TaskModel> models = tasks.Select(t => new TaskModel
            {
                Id = t.Id,
                TodoListId = t.TodoListId,
                Title = t.Title,
                Description = t.Description,
                DueDate = t.DueDate,
                Status = t.Status.ToString(),
                AssigneeId = t.AssigneeId,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt,
                IsOverdue = t.IsOverdue,
            }).ToList();

            object response = CreatePaginatedResponse(models, totalCount, pageNumber, pageSize, status, normalizedSortBy, sortOrder);

            return this.Ok(response);
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorRetrievingAssignedTasks(this.logger, ex);
            return this.StatusCode(500, new { error = "A database error occurred while retrieving assigned tasks." });
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgumentRetrievingAssignedTasks(this.logger, ex);
            return this.BadRequest(new { error = ex.Message });
        }
        catch
        {
            Log.UnexpectedErrorRetrievingAssignedTasks(this.logger);
            throw;
        }
    }

    /// <summary>
    /// Updates the status of an assigned task.
    /// Allows changing task status without navigating to the task details page.
    /// </summary>
    /// <param name="taskId">The task ID.</param>
    /// <param name="request">The status update request.</param>
    /// <returns>The updated task.</returns>
    /// <response code="200">Task status updated successfully.</response>
    /// <response code="400">Invalid input data.</response>
    /// <response code="404">Task not found or user is not authorized.</response>
    /// <response code="500">Internal server error.</response>
    [HttpPatch("{taskId}/status")]
    [ProducesResponseType(typeof(TaskModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TaskModel>> UpdateTaskStatus(
    int taskId,
    [FromBody] UpdateTaskStatusRequest request)
    {
        ActionResult<TaskModel>? prepError = this.ValidateAndPrepareUpdateTaskStatus(request, out UpdateTaskStatusPreparationResult? prepResult);
        if (prepError != null)
        {
            return prepError;
        }

        (string? userId, TaskStatus newStatus) = prepResult!;

        try
        {
            Task? task = await this.assignedTaskService.UpdateTaskStatusAsync(taskId, newStatus, userId);

            if (task == null)
            {
                Log.FailedToUpdateTaskStatus(this.logger, taskId, userId);
                return this.NotFound(new { error = $"Task with ID {taskId} not found or you don't have permission to update it." });
            }

            TaskModel model = new TaskModel
            {
                Id = task.Id,
                TodoListId = task.TodoListId,
                Title = task.Title,
                Description = task.Description,
                DueDate = task.DueDate,
                Status = task.Status.ToString(),
                AssigneeId = task.AssigneeId,
                CreatedAt = task.CreatedAt,
                UpdatedAt = task.UpdatedAt,
                IsOverdue = task.IsOverdue,
            };

            return this.Ok(model);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            Log.ConcurrencyConflictUpdatingTaskStatus(this.logger, taskId, ex);
            return this.Conflict(new { error = "The task was modified by another user. Please refresh and try again." });
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorUpdatingTaskStatus(this.logger, taskId, ex);
            return this.StatusCode(500, new { error = "A database error occurred while updating the task status." });
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgumentUpdatingTaskStatus(this.logger, taskId, ex);
            return this.BadRequest(new { error = ex.Message });
        }
        catch
        {
            Log.UnexpectedErrorUpdatingTaskStatus(this.logger, taskId);
            throw;
        }
    }

    /// <summary>
    /// Creates the paginated response object.
    /// </summary>
    private static object CreatePaginatedResponse(
        List<TaskModel> models,
        int totalCount,
        int pageNumber,
        int pageSize,
        string? status,
        string? sortBy,
        string sortOrder)
    {
        return new
        {
            items = models,
            totalCount,
            pageNumber,
            pageSize,
            totalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
            hasNextPage = pageNumber * pageSize < totalCount,
            hasPreviousPage = pageNumber > 1,
            filters = new
            {
                status = status ?? "active",
                sortBy = sortBy ?? "default",
                sortOrder,
            },
        };
    }

    private sealed record GetAssignedTasksPreparationResult(
        string userId,
        TaskStatus? statusFilter,
        string? normalizedSortBy);

    private ActionResult<object>? ValidateAndPrepareGetAssignedTasks(
                string? status,
                string? sortBy,
                string sortOrder,
                int pageNumber,
                int pageSize,
                out GetAssignedTasksPreparationResult? result)
    {
        result = null;
        string? normalizedSortBy = sortBy == "default" ? null : sortBy;

        BadRequestObjectResult? validationResult = this.ValidateGetAssignedTasksParameters(pageNumber, pageSize, sortOrder, normalizedSortBy);
        if (validationResult != null)
        {
            return validationResult;
        }

        (string? resolvedUserId, IActionResult? error) = this.GetCurrentUserIdOrUnauthorized();
        if (error != null)
        {
            return (ActionResult)error;
        }

        (TaskStatus? parsedStatus, ActionResult? statusParseError) = this.ParseStatusFilter(status);
        if (statusParseError != null)
        {
            return statusParseError;
        }

        ArgumentNullException.ThrowIfNull(resolvedUserId);

        result = new GetAssignedTasksPreparationResult(resolvedUserId, parsedStatus, normalizedSortBy);

        return null;
    }

    private sealed record UpdateTaskStatusPreparationResult(
        string userId,
        TaskStatus newStatus);

    private ActionResult<TaskModel>? ValidateAndPrepareUpdateTaskStatus(
    UpdateTaskStatusRequest? request,
    out UpdateTaskStatusPreparationResult? result)
    {
        result = null;

        if (request == null)
        {
            return this.BadRequest(new { error = "Request body is required." });
        }

        if (!this.ModelState.IsValid)
        {
            return this.BadRequest(this.ModelState);
        }

        if (!Enum.TryParse(request.Status, true, out TaskStatus newStatus))
        {
            return this.BadRequest(new { error = "Invalid status value. Must be NotStarted, InProgress, or Completed." });
        }

        (string? resolvedUserId, IActionResult? error) = this.GetCurrentUserIdOrUnauthorized();
        if (error != null)
        {
            return (ActionResult<TaskModel>)(ActionResult)error;
        }

        ArgumentNullException.ThrowIfNull(resolvedUserId);

        result = new UpdateTaskStatusPreparationResult(resolvedUserId, newStatus);

        return null;
    }

    /// <summary>
    /// Validates the input parameters for GetAssignedTasks.
    /// </summary>
    private BadRequestObjectResult? ValidateGetAssignedTasksParameters(int pageNumber, int pageSize, string sortOrder, string? sortBy)
    {
        if (pageNumber < 1)
        {
            Log.InvalidPageNumber(this.logger, pageNumber);
            return this.BadRequest(new { error = "Page number must be greater than 0." });
        }

        if (pageSize < 1 || pageSize > 100)
        {
            Log.InvalidPageSize(this.logger, pageSize);
            return this.BadRequest(new { error = "Page size must be between 1 and 100." });
        }

        if (sortOrder?.ToLower(CultureInfo.CurrentCulture) != "asc" && sortOrder?.ToLower(CultureInfo.CurrentCulture) != "desc")
        {
            Log.InvalidSortOrder(this.logger, sortOrder ?? string.Empty);
            return this.BadRequest(new { error = "Sort order must be 'asc' or 'desc'." });
        }

        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            string[] validSortFields = new[] { "title", "duedate" };
            if (!validSortFields.Contains(sortBy.ToLower(CultureInfo.CurrentCulture)))
            {
                Log.InvalidSortField(this.logger, sortBy);
                return this.BadRequest(new { error = "Sort by must be 'title' or 'duedate'." });
            }
        }

        return null;
    }

    /// <summary>
    /// Parses the status filter parameter.
    /// </summary>
    private (TaskStatus? statusFilter, ActionResult? error) ParseStatusFilter(string? status)
    {
        // Handle null or "all" status
        if (string.IsNullOrWhiteSpace(status) || status.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            TaskStatus? filterValue = status?.Equals("all", StringComparison.OrdinalIgnoreCase) == true
                ? (TaskStatus)(-1) // Special value for "all"
                : null;           // Default (active tasks)

            return (filterValue, null);
        }

        // Try to parse the status
        if (!Enum.TryParse(status, true, out TaskStatus parsedStatus))
        {
            BadRequestObjectResult error = this.BadRequest(new { error = "Invalid status value. Must be NotStarted, InProgress, Completed, or 'all'." });
            return (null, error);
        }

        return (parsedStatus, null);
    }

    private static partial class Log
    {
        [LoggerMessage(
             EventId = 4001,
             Level = LogLevel.Warning,
             Message = "Invalid page number: {pageNumber}")]
        public static partial void InvalidPageNumber(ILogger logger, int pageNumber);

        [LoggerMessage(
            EventId = 4002,
            Level = LogLevel.Warning,
            Message = "Invalid page size: {pageSize}")]
        public static partial void InvalidPageSize(ILogger logger, int pageSize);

        [LoggerMessage(
            EventId = 4003,
            Level = LogLevel.Warning,
            Message = "Invalid sort order: {sortOrder}")]
        public static partial void InvalidSortOrder(ILogger logger, string sortOrder);

        [LoggerMessage(
            EventId = 4004,
            Level = LogLevel.Warning,
            Message = "Invalid sort field: {sortBy}")]
        public static partial void InvalidSortField(ILogger logger, string sortBy);

        [LoggerMessage(
            EventId = 4005,
            Level = LogLevel.Error,
            Message = "Database error while retrieving assigned tasks")]
        public static partial void DatabaseErrorRetrievingAssignedTasks(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 4006,
            Level = LogLevel.Warning,
            Message = "Invalid argument while retrieving assigned tasks")]
        public static partial void InvalidArgumentRetrievingAssignedTasks(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 4007,
            Level = LogLevel.Error,
            Message = "Unexpected error retrieving assigned tasks")]
        public static partial void UnexpectedErrorRetrievingAssignedTasks(ILogger logger);

        [LoggerMessage(
            EventId = 4010,
            Level = LogLevel.Warning,
            Message = "Failed to update status of task {taskId} for user {userId}")]
        public static partial void FailedToUpdateTaskStatus(ILogger logger, int taskId, string userId);

        [LoggerMessage(
            EventId = 4011,
            Level = LogLevel.Warning,
            Message = "Concurrency conflict while updating status of task {taskId}")]
        public static partial void ConcurrencyConflictUpdatingTaskStatus(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 4012,
            Level = LogLevel.Error,
            Message = "Database error while updating status of task {taskId}")]
        public static partial void DatabaseErrorUpdatingTaskStatus(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 4013,
            Level = LogLevel.Warning,
            Message = "Invalid argument while updating status of task {taskId}")]
        public static partial void InvalidArgumentUpdatingTaskStatus(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 4014,
            Level = LogLevel.Error,
            Message = "Unexpected error updating status of task {taskId}")]
        public static partial void UnexpectedErrorUpdatingTaskStatus(ILogger logger, int taskId);
    }
}
