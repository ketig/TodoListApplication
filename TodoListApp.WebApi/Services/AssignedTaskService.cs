namespace TodoListApp.WebApi.Services;

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Contracts;
using TodoListApp.WebApi.Data;
using TodoListApp.WebApi.Models.Entities;

/// <summary>
/// Service implementation for managing assigned tasks.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
internal sealed partial class AssignedTaskService : IAssignedTaskService
{
    private readonly TodoListDbContext context;
    private readonly ILogger<AssignedTaskService> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AssignedTaskService"/> class.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="logger">The logger.</param>
    public AssignedTaskService(
        TodoListDbContext context,
        ILogger<AssignedTaskService> logger)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public Task<(List<Task> Tasks, int TotalCount)> GetAssignedTasksAsync(
    string userId,
    TaskStatus? statusFilter = null,
    string? sortBy = null,
    string sortOrder = "asc",
    int pageNumber = 1,
    int pageSize = 10)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User ID cannot be null or empty.", nameof(userId));
        }

        return this.GetAssignedTasksCoreAsync(userId, statusFilter, sortBy, sortOrder, pageNumber, pageSize);
    }

    /// <inheritdoc/>
    public Task<Task?> UpdateTaskStatusAsync(
    int taskId,
    TaskStatus newStatus,
    string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User ID cannot be null or empty.", nameof(userId));
        }

        return this.UpdateTaskStatusCoreAsync(taskId, newStatus, userId);
    }

    /// <summary>
    /// Applies sorting to the task query based on the specified criteria.
    /// </summary>
    /// <param name="query">The task query.</param>
    /// <param name="sortBy">The field to sort by ("title" or "duedate").</param>
    /// <param name="sortOrder">The sort order ("asc" or "desc").</param>
    /// <returns>The sorted query.</returns>
    private static IQueryable<TaskEntity> ApplySorting(
        IQueryable<TaskEntity> query,
        string? sortBy,
        string sortOrder)
    {
        var isDescending = sortOrder?.ToLower(CultureInfo.CurrentCulture) == "desc";

        return sortBy?.ToLower(CultureInfo.CurrentCulture) switch
        {
            "title" => isDescending
                ? query.OrderByDescending(t => t.Title)
                : query.OrderBy(t => t.Title),

            "duedate" => isDescending
                ? query.OrderByDescending(t => t.DueDate).ThenByDescending(t => t.CreatedAt)
                : query.OrderBy(t => t.DueDate).ThenBy(t => t.CreatedAt),

            // Default sorting: Status (active first), then DueDate, then CreatedAt
            _ => query
                .OrderBy(t => t.Status)
                .ThenBy(t => t.DueDate)
                .ThenByDescending(t => t.CreatedAt),
        };
    }

    private async Task<Task?> UpdateTaskStatusCoreAsync(
        int taskId,
        TaskStatus newStatus,
        string userId)
    {
        try
        {
            Log.UpdatingTaskStatus(this.logger, taskId, newStatus, userId);

            var entity = await this.context.Tasks
                .Include(t => t.TodoList)
                .FirstOrDefaultAsync(t => t.Id == taskId);

            if (entity == null)
            {
                Log.TaskNotFound(this.logger, taskId);
                return null;
            }

            var isAssignee = entity.AssigneeId == userId;
            var isListOwner = entity.TodoList.OwnerId == userId;

            if (!isAssignee && !isListOwner)
            {
                Log.UserNotAuthorized(this.logger, userId, taskId);
                return null;
            }

            entity.Status = newStatus;
            entity.UpdatedAt = DateTime.UtcNow;

#pragma warning disable IDE0058
            await this.context.SaveChangesAsync();
#pragma warning restore IDE0058

            Log.UpdatedTaskStatus(this.logger, taskId, newStatus);

            return new Task
            {
                Id = entity.Id,
                TodoListId = entity.TodoListId,
                Title = entity.Title,
                Description = entity.Description,
                DueDate = entity.DueDate,
                Status = entity.Status,
                AssigneeId = entity.AssigneeId,
                CreatedAt = entity.CreatedAt,
                UpdatedAt = entity.UpdatedAt ?? DateTime.UtcNow,
            };
        }
        catch (Exception ex)
        {
            Log.ErrorUpdatingTaskStatus(this.logger, ex, taskId);
            throw;
        }
    }

    private async Task<(List<Task> Tasks, int TotalCount)> GetAssignedTasksCoreAsync(
        string userId,
        TaskStatus? statusFilter = null,
        string? sortBy = null,
        string sortOrder = "asc",
        int pageNumber = 1,
        int pageSize = 10)
    {
        try
        {
            Log.GettingAssignedTasks(this.logger, userId, statusFilter, sortBy);

            var query = this.context.Tasks
                .Include(t => t.TodoList)
                .Where(t => t.AssigneeId == userId);

            if (statusFilter.HasValue)
            {
                if ((int)statusFilter.Value != -1)
                {
                    query = query.Where(t => t.Status == statusFilter.Value);
                }
            }
            else
            {
                query = query.Where(t => t.Status == TaskStatus.NotStarted || t.Status == TaskStatus.InProgress);
            }

            query = ApplySorting(query, sortBy, sortOrder);

            var totalCount = await query.CountAsync();

            var entities = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var tasks = entities.Select(e => new Task
            {
                Id = e.Id,
                TodoListId = e.TodoListId,
                Title = e.Title,
                Description = e.Description,
                DueDate = e.DueDate,
                Status = e.Status,
                AssigneeId = e.AssigneeId,
                CreatedAt = e.CreatedAt,
                UpdatedAt = e.UpdatedAt ?? DateTime.UtcNow,
            }).ToList();

            Log.RetrievedAssignedTasks(this.logger, tasks.Count, userId);

            return (tasks, totalCount);
        }
        catch (Exception ex)
        {
            Log.ErrorGettingAssignedTasks(this.logger, ex, userId);
            throw;
        }
    }

    /// <summary>
    /// High-performance logging methods using LoggerMessage delegates.
    /// </summary>
    private static partial class Log
    {
        [LoggerMessage(
            EventId = 4001,
            Level = LogLevel.Information,
            Message = "Getting assigned tasks for user {UserId}, filter: {Filter}, sort: {Sort}")]
        public static partial void GettingAssignedTasks(
            ILogger logger,
            string userId,
            TaskStatus? filter,
            string? sort);

        [LoggerMessage(
            EventId = 4002,
            Level = LogLevel.Information,
            Message = "Retrieved {Count} assigned tasks for user {UserId}")]
        public static partial void RetrievedAssignedTasks(
            ILogger logger,
            int count,
            string userId);

        [LoggerMessage(
            EventId = 4003,
            Level = LogLevel.Error,
            Message = "Error getting assigned tasks for user {UserId}")]
        public static partial void ErrorGettingAssignedTasks(
            ILogger logger,
            Exception ex,
            string userId);

        [LoggerMessage(
            EventId = 4004,
            Level = LogLevel.Information,
            Message = "Updating status of task {TaskId} to {Status} for user {UserId}")]
        public static partial void UpdatingTaskStatus(
            ILogger logger,
            int taskId,
            TaskStatus status,
            string userId);

        [LoggerMessage(
            EventId = 4005,
            Level = LogLevel.Warning,
            Message = "Task {TaskId} not found")]
        public static partial void TaskNotFound(
            ILogger logger,
            int taskId);

        [LoggerMessage(
            EventId = 4006,
            Level = LogLevel.Warning,
            Message = "User {UserId} is not authorized to update task {TaskId}")]
        public static partial void UserNotAuthorized(
            ILogger logger,
            string userId,
            int taskId);

        [LoggerMessage(
            EventId = 4007,
            Level = LogLevel.Information,
            Message = "Updated status of task {TaskId} to {Status}")]
        public static partial void UpdatedTaskStatus(
            ILogger logger,
            int taskId,
            TaskStatus status);

        [LoggerMessage(
            EventId = 4008,
            Level = LogLevel.Error,
            Message = "Error updating status of task {TaskId}")]
        public static partial void ErrorUpdatingTaskStatus(
            ILogger logger,
            Exception ex,
            int taskId);
    }
}
