namespace TodoListApp.WebApi.Controllers;

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Contracts;
using TodoListApp.WebApi.Models;
using TodoListApp.WebApi.Models.DTOs;
using TodoListApp.WebApi.Models.Entities;

/// <summary>
/// Controller for managing tasks.
/// </summary>
[Route("api/todolists/{todoListId}/tasks")]
[ApiController]
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed partial class TasksController : BaseApiController
{
    private readonly ITaskDatabaseService taskService;
    private readonly ILogger<TasksController> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TasksController"/> class.
    /// </summary>
    /// <param name="taskService">The task service.</param>
    /// <param name="logger">The logger.</param>
    public TasksController(
        ITaskDatabaseService taskService,
        ILogger<TasksController> logger)
    {
        this.taskService = taskService ?? throw new ArgumentNullException(nameof(taskService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets a paginated list of tasks in a to-do list.
    /// Tasks that are overdue are marked with IsOverdue flag.
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <param name="pageNumber">The page number (default: 1).</param>
    /// <param name="pageSize">The page size (default: 10, max: 100).</param>
    /// <returns>A paginated list of tasks in JSON format.</returns>
    /// <response code="200">Returns the list of tasks.</response>
    /// <response code="400">Invalid parameters.</response>
    /// <response code="404">To-do list not found.</response>
    /// <response code="500">Internal server error.</response>
    [HttpGet]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public Task<ActionResult<object>> GetTasks(
    int todoListId,
    [FromQuery] int pageNumber = 1,
    [FromQuery] int pageSize = 10)
    {
        if (pageNumber < 1)
        {
            TasksControllerLogs.InvalidPageNumber(this.logger, pageNumber);
            return Task.FromResult<ActionResult<object>>(this.BadRequest(new { error = "Page number must be greater than 0." }));
        }

        if (pageSize < 1 || pageSize > 100)
        {
            TasksControllerLogs.InvalidPageSize(this.logger, pageSize);
            return Task.FromResult<ActionResult<object>>(this.BadRequest(new { error = "Page size must be between 1 and 100." }));
        }

        var (userId, error) = this.GetCurrentUserIdOrUnauthorized();
        if (error != null)
        {
            return Task.FromResult<ActionResult<object>>((ActionResult)error);
        }

        ArgumentNullException.ThrowIfNull(userId);

        return this.GetTasksCoreAsync(todoListId, userId, pageNumber, pageSize);
    }

    /// <summary>
    /// Gets a specific task by ID (task details page).
    /// The response includes IsOverdue flag for highlighting.
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <param name="taskId">The task ID.</param>
    /// <returns>The task details in JSON format.</returns>
    /// <response code="200">Returns the task details.</response>
    /// <response code="404">Task not found or user has no access.</response>
    /// <response code="500">Internal server error.</response>
    [HttpGet("{taskId}")]
    [ProducesResponseType(typeof(TaskModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public Task<ActionResult<TaskModel>> GetTask(int todoListId, int taskId)
    {
        var (userId, error) = this.GetCurrentUserIdOrUnauthorized();
        if (error != null)
        {
            return Task.FromResult<ActionResult<TaskModel>>((ActionResult)error);
        }

        ArgumentNullException.ThrowIfNull(userId);

        return this.GetTaskCoreAsync(todoListId, taskId, userId);
    }

    /// <summary>
    /// Creates a new task in a to-do list.
    /// The task is automatically assigned to the user who creates it.
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <param name="request">The task data in JSON format.</param>
    /// <returns>The created task.</returns>
    /// <response code="201">Task created successfully.</response>
    /// <response code="400">Invalid input data.</response>
    /// <response code="404">To-do list not found.</response>
    /// <response code="500">Internal server error.</response>
    [HttpPost]
    [ProducesResponseType(typeof(TaskModel), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public Task<ActionResult<TaskModel>> CreateTask(
    int todoListId,
    [FromBody] CreateTaskRequest request)
    {
        if (request == null)
        {
            return Task.FromResult<ActionResult<TaskModel>>(this.BadRequest(new { error = "Request body is required." }));
        }

        if (!this.ModelState.IsValid)
        {
            return Task.FromResult<ActionResult<TaskModel>>(this.BadRequest(this.ModelState));
        }

        var (userId, error) = this.GetCurrentUserIdOrUnauthorized();
        if (error != null)
        {
            return Task.FromResult<ActionResult<TaskModel>>((ActionResult)error);
        }

        ArgumentNullException.ThrowIfNull(userId);

        return this.CreateTaskCoreAsync(todoListId, request, userId);
    }

    /// <summary>
    /// Updates an existing task.
    /// </summary>
    /// <param name="taskId">The task ID.</param>
    /// <param name="request">The updated task data in JSON format.</param>
    /// <returns>No content if successful.</returns>
    /// <response code="204">Task updated successfully.</response>
    /// <response code="400">Invalid input data.</response>
    /// <response code="404">Task not found or user is not the owner.</response>
    /// <response code="500">Internal server error.</response>
    [HttpPut("{taskId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> UpdateTask(
    int taskId,
    [FromBody] UpdateTaskRequest request)
    {
        if (request == null)
        {
            return Task.FromResult<IActionResult>(this.BadRequest(new { error = "Request body is required." }));
        }

        if (!this.ModelState.IsValid)
        {
            return Task.FromResult<IActionResult>(this.BadRequest(this.ModelState));
        }

        if (!Enum.TryParse<TaskStatus>(request.Status, true, out var status))
        {
            return Task.FromResult<IActionResult>(this.BadRequest(new { error = "Invalid status value. Must be NotStarted, InProgress, or Completed." }));
        }

        var (userId, error) = this.GetCurrentUserIdOrUnauthorized();
        if (error != null)
        {
            return Task.FromResult<IActionResult>((ActionResult)error);
        }

        ArgumentNullException.ThrowIfNull(userId);

        return this.UpdateTaskCoreAsync(taskId, request, status, userId);
    }

    /// <summary>
    /// Deletes a task from a to-do list.
    /// </summary>
    /// <param name="taskId">The task ID.</param>
    /// <returns>No content if successful.</returns>
    /// <response code="204">Task deleted successfully.</response>
    /// <response code="404">Task not found or user is not the owner.</response>
    /// <response code="500">Internal server error.</response>
    [HttpDelete("{taskId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> DeleteTask(int taskId)
    {
        var (userId, error) = this.GetCurrentUserIdOrUnauthorized();
        if (error != null)
        {
            return Task.FromResult<IActionResult>((ActionResult)error);
        }

        ArgumentNullException.ThrowIfNull(userId);

        return this.DeleteTaskCoreAsync(taskId, userId);
    }

    private async Task<ActionResult<TaskModel>> CreateTaskCoreAsync(
    int todoListId,
    CreateTaskRequest request,
    string userId)
    {
        try
        {
            var task = await this.taskService.CreateTaskAsync(
                todoListId,
                request.Title,
                request.Description,
                request.DueDate,
                userId);

            var model = new TaskModel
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

            return this.CreatedAtAction(
                nameof(this.GetTask),
                new { todoListId, taskId = model.Id },
                model);
        }
        catch (UnauthorizedAccessException ex)
        {
            TasksControllerLogs.UnauthorizedListAccess(this.logger, ex, todoListId);
            return this.NotFound(new { error = $"To-do list with ID {todoListId} not found." });
        }
        catch (DbUpdateException ex)
        {
            TasksControllerLogs.DatabaseErrorCreatingTask(this.logger, ex, todoListId);
            return this.StatusCode(500, new { error = "A database error occurred while creating the task." });
        }
        catch (ArgumentException ex)
        {
            TasksControllerLogs.InvalidArgumentCreatingTask(this.logger, ex, todoListId);
            return this.BadRequest(new { error = ex.Message });
        }
        catch
        {
            TasksControllerLogs.UnexpectedErrorCreatingTask(this.logger, todoListId);
            throw;
        }
    }

    private async Task<IActionResult> DeleteTaskCoreAsync(int taskId, string userId)
    {
        try
        {
            var success = await this.taskService.DeleteTaskAsync(taskId, userId);

            if (!success)
            {
                TasksControllerLogs.FailedToDeleteTask(this.logger, taskId, userId);
                return this.NotFound(new { error = $"Task with ID {taskId} not found or you don't have permission to delete it." });
            }

            return this.NoContent();
        }
        catch (DbUpdateException ex)
        {
            TasksControllerLogs.DatabaseErrorDeletingTask(this.logger, ex, taskId);
            return this.StatusCode(500, new { error = "A database error occurred while deleting the task." });
        }
        catch (ArgumentException ex)
        {
            TasksControllerLogs.InvalidArgumentDeletingTask(this.logger, ex, taskId);
            return this.BadRequest(new { error = ex.Message });
        }
        catch
        {
            TasksControllerLogs.UnexpectedErrorDeletingTask(this.logger, taskId);
            throw;
        }
    }

    private async Task<IActionResult> UpdateTaskCoreAsync(
    int taskId,
    UpdateTaskRequest request,
    TaskStatus status,
    string userId)
    {
        try
        {
            var success = await this.taskService.UpdateTaskAsync(
                taskId,
                request.Title,
                request.Description,
                request.DueDate,
                status,
                request.AssigneeId,
                userId);

            if (!success)
            {
                TasksControllerLogs.FailedToUpdateTask(this.logger, taskId, userId);
                return this.NotFound(new { error = $"Task with ID {taskId} not found or you don't have permission to update it." });
            }

            return this.NoContent();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            TasksControllerLogs.ConcurrencyConflictUpdatingTask(this.logger, ex, taskId);
            return this.Conflict(new { error = "The task was modified by another user. Please refresh and try again." });
        }
        catch (DbUpdateException ex)
        {
            TasksControllerLogs.DatabaseErrorUpdatingTask(this.logger, ex, taskId);
            return this.StatusCode(500, new { error = "A database error occurred while updating the task." });
        }
        catch (ArgumentException ex)
        {
            TasksControllerLogs.InvalidArgumentUpdatingTask(this.logger, ex, taskId);
            return this.BadRequest(new { error = ex.Message });
        }
        catch
        {
            TasksControllerLogs.UnexpectedErrorUpdatingTask(this.logger, taskId);
            throw;
        }
    }

    private async Task<ActionResult<object>> GetTasksCoreAsync(
    int todoListId,
    string userId,
    int pageNumber,
    int pageSize)
    {
        try
        {
            var (tasks, totalCount) = await this.taskService.GetTasksAsync(todoListId, userId, pageNumber, pageSize);

            var models = tasks.Select(t => new TaskModel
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

            var response = new
            {
                items = models,
                totalCount,
                pageNumber,
                pageSize,
                totalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
                hasNextPage = pageNumber * pageSize < totalCount,
                hasPreviousPage = pageNumber > 1,
            };

            return this.Ok(response);
        }
        catch (DbUpdateException ex)
        {
            TasksControllerLogs.DatabaseErrorRetrievingTasks(this.logger, ex, todoListId);
            return this.StatusCode(500, new { error = "A database error occurred while retrieving tasks." });
        }
        catch (ArgumentException ex)
        {
            TasksControllerLogs.InvalidArgumentRetrievingTasks(this.logger, ex, todoListId);
            return this.BadRequest(new { error = ex.Message });
        }
        catch
        {
            TasksControllerLogs.UnexpectedErrorRetrievingTasks(this.logger, todoListId);
            throw;
        }
    }

    private async Task<ActionResult<TaskModel>> GetTaskCoreAsync(int todoListId, int taskId, string userId)
    {
        try
        {
            var task = await this.taskService.GetTaskByIdAsync(taskId, userId);

            if (task == null || task.TodoListId != todoListId)
            {
                TasksControllerLogs.TaskNotFoundInList(this.logger, taskId, todoListId, userId);
                return this.NotFound(new { error = $"Task with ID {taskId} not found." });
            }

            var model = new TaskModel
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
        catch (DbUpdateException ex)
        {
            TasksControllerLogs.DatabaseErrorRetrievingTask(this.logger, ex, taskId);
            return this.StatusCode(500, new { error = "A database error occurred while retrieving the task." });
        }
        catch (ArgumentException ex)
        {
            TasksControllerLogs.InvalidArgumentRetrievingTask(this.logger, ex, taskId);
            return this.BadRequest(new { error = ex.Message });
        }
        catch
        {
            TasksControllerLogs.UnexpectedErrorRetrievingTask(this.logger, taskId);
            throw;
        }
    }

    internal static partial class TasksControllerLogs
    {
        // Warning logs
        [LoggerMessage(
            EventId = 1001,
            Level = LogLevel.Warning,
            Message = "Invalid page number: {PageNumber}")]
        public static partial void InvalidPageNumber(
             ILogger logger,
            int pageNumber);

        [LoggerMessage(
            EventId = 1002,
            Level = LogLevel.Warning,
            Message = "Invalid page size: {PageSize}")]
        public static partial void InvalidPageSize(
             ILogger logger,
            int pageSize);

        [LoggerMessage(
            EventId = 1003,
            Level = LogLevel.Warning,
            Message = "Task {TaskId} not found in list {ListId} for user {UserId}")]
        public static partial void TaskNotFoundInList(
             ILogger logger,
            int taskId,
            int listId,
            string userId);

        [LoggerMessage(
            EventId = 1004,
            Level = LogLevel.Warning,
            Message = "User does not have access to list {ListId}")]
        public static partial void UnauthorizedListAccess(
             ILogger logger,
            Exception ex,
            int listId);

        [LoggerMessage(
            EventId = 1005,
            Level = LogLevel.Warning,
            Message = "Invalid argument while retrieving tasks for list {ListId}")]
        public static partial void InvalidArgumentRetrievingTasks(
             ILogger logger,
            Exception ex,
            int listId);

        [LoggerMessage(
            EventId = 1006,
            Level = LogLevel.Warning,
            Message = "Invalid argument while retrieving task {TaskId}")]
        public static partial void InvalidArgumentRetrievingTask(
             ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 1007,
            Level = LogLevel.Warning,
            Message = "Invalid argument while creating task in list {ListId}")]
        public static partial void InvalidArgumentCreatingTask(
             ILogger logger,
            Exception ex,
            int listId);

        [LoggerMessage(
            EventId = 1008,
            Level = LogLevel.Warning,
            Message = "Failed to update task {TaskId} for user {UserId}")]
        public static partial void FailedToUpdateTask(
             ILogger logger,
            int taskId,
            string userId);

        [LoggerMessage(
            EventId = 1009,
            Level = LogLevel.Warning,
            Message = "Concurrency conflict while updating task {TaskId}")]
        public static partial void ConcurrencyConflictUpdatingTask(
             ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 1010,
            Level = LogLevel.Warning,
            Message = "Invalid argument while updating task {TaskId}")]
        public static partial void InvalidArgumentUpdatingTask(
             ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 1011,
            Level = LogLevel.Warning,
            Message = "Failed to delete task {TaskId} for user {UserId}")]
        public static partial void FailedToDeleteTask(
             ILogger logger,
            int taskId,
            string userId);

        [LoggerMessage(
            EventId = 1012,
            Level = LogLevel.Warning,
            Message = "Invalid argument while deleting task {TaskId}")]
        public static partial void InvalidArgumentDeletingTask(
             ILogger logger,
            Exception ex,
            int taskId);

        // Error logs
        [LoggerMessage(
            EventId = 2001,
            Level = LogLevel.Error,
            Message = "Database error while retrieving tasks for list {ListId}")]
        public static partial void DatabaseErrorRetrievingTasks(
             ILogger logger,
            Exception ex,
            int listId);

        [LoggerMessage(
            EventId = 2002,
            Level = LogLevel.Error,
            Message = "Database error while retrieving task {TaskId}")]
        public static partial void DatabaseErrorRetrievingTask(
             ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 2003,
            Level = LogLevel.Error,
            Message = "Database error while creating task in list {ListId}")]
        public static partial void DatabaseErrorCreatingTask(
             ILogger logger,
            Exception ex,
            int listId);

        [LoggerMessage(
            EventId = 2004,
            Level = LogLevel.Error,
            Message = "Database error while updating task {TaskId}")]
        public static partial void DatabaseErrorUpdatingTask(
             ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 2005,
            Level = LogLevel.Error,
            Message = "Database error while deleting task {TaskId}")]
        public static partial void DatabaseErrorDeletingTask(
             ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 2006,
            Level = LogLevel.Error,
            Message = "Unexpected error retrieving tasks for list {ListId}")]
        public static partial void UnexpectedErrorRetrievingTasks(
             ILogger logger,
            int listId);

        [LoggerMessage(
            EventId = 2007,
            Level = LogLevel.Error,
            Message = "Unexpected error retrieving task {TaskId}")]
        public static partial void UnexpectedErrorRetrievingTask(
             ILogger logger,
            int taskId);

        [LoggerMessage(
            EventId = 2008,
            Level = LogLevel.Error,
            Message = "Unexpected error creating task in list {ListId}")]
        public static partial void UnexpectedErrorCreatingTask(
             ILogger logger,
            int listId);

        [LoggerMessage(
            EventId = 2009,
            Level = LogLevel.Error,
            Message = "Unexpected error updating task {TaskId}")]
        public static partial void UnexpectedErrorUpdatingTask(
             ILogger logger,
            int taskId);

        [LoggerMessage(
            EventId = 2010,
            Level = LogLevel.Error,
            Message = "Unexpected error deleting task {TaskId}")]
        public static partial void UnexpectedErrorDeletingTask(
            ILogger logger,
            int taskId);
    }
}
