namespace TodoListApp.WebApi.Services;

using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Contracts;
using TodoListApp.WebApi.Data;
using TodoListApp.WebApi.Models.Entities;

/// <summary>
/// Service implementation for managing tasks in the database.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
internal sealed partial class TaskDatabaseService : ITaskDatabaseService
{
    private const string UserIdCannotBeNullOrEmpty = "User ID cannot be null or empty.";
    private readonly TodoListDbContext context;
    private readonly ILogger<TaskDatabaseService> logger;
    private readonly ITodoListDatabaseService todoListService;

    /// <summary>
    /// Initializes a new instance of the <see cref="TaskDatabaseService"/> class.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="todoListService">The to-do list service.</param>
    public TaskDatabaseService(
        TodoListDbContext context,
        ILogger<TaskDatabaseService> logger,
        ITodoListDatabaseService todoListService)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.todoListService = todoListService ?? throw new ArgumentNullException(nameof(todoListService));
    }

    /// <inheritdoc/>
    public Task<(List<Task> Tasks, int TotalCount)> GetTasksAsync(
        int todoListId,
        string userId,
        int pageNumber = 1,
        int pageSize = 10)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdCannotBeNullOrEmpty, nameof(userId));
        }

        return this.GetTasksCoreAsync(todoListId, userId, pageNumber, pageSize);
    }

    /// <inheritdoc/>
    public Task<Task?> GetTaskByIdAsync(int taskId, string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdCannotBeNullOrEmpty, nameof(userId));
        }

        return this.GetTaskByIdCoreAsync(taskId, userId);
    }

    /// <inheritdoc/>
    public Task<Task> CreateTaskAsync(
        int todoListId,
        string title,
        string? description,
        DateTime? dueDate,
        string userId)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title cannot be null or empty.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdCannotBeNullOrEmpty, nameof(userId));
        }

        return this.CreateTaskCoreAsync(todoListId, title, description, dueDate, userId);
    }

    /// <inheritdoc/>
    public Task<bool> UpdateTaskAsync(
        int taskId,
        string title,
        string? description,
        DateTime? dueDate,
        TaskStatus status,
        string? assigneeId,
        string userId)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title cannot be null or empty.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdCannotBeNullOrEmpty, nameof(userId));
        }

        return this.UpdateTaskCoreAsync(taskId, title, description, dueDate, status, assigneeId, userId);
    }

    /// <inheritdoc/>
    public Task<bool> DeleteTaskAsync(int taskId, string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdCannotBeNullOrEmpty, nameof(userId));
        }

        return this.DeleteTaskCoreAsync(taskId, userId);
    }

    /// <inheritdoc/>
    public async Task<bool> HasAccessToTaskAsync(int taskId, string userId)
    {
        var task = await this.context.Tasks
            .Include(t => t.TodoList)
            .FirstOrDefaultAsync(t => t.Id == taskId);

        if (task == null)
        {
            return false;
        }

        return await this.todoListService.HasAccessAsync(task.TodoListId, userId);
    }

    private async Task<(List<Task> Tasks, int TotalCount)> GetTasksCoreAsync(
        int todoListId,
        string userId,
        int pageNumber = 1,
        int pageSize = 10)
    {
        try
        {
            var hasAccess = await this.todoListService.HasAccessAsync(todoListId, userId);

            if (!hasAccess)
            {
                Log.UserNoAccessToList(this.logger, userId, todoListId);
                return (new List<Task>(), 0);
            }

            Log.GettingTasks(this.logger, todoListId, pageNumber);

            var query = this.context.Tasks
                .Where(t => t.TodoListId == todoListId);

            var totalCount = await query.CountAsync();

            var entities = await query
                .OrderBy(t => t.Status)
                .ThenBy(t => t.DueDate)
                .ThenByDescending(t => t.CreatedAt)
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

            Log.RetrievedTasks(this.logger, tasks.Count, todoListId);

            return (tasks, totalCount);
        }
        catch (Exception ex)
        {
            Log.ErrorGettingTasks(this.logger, ex, todoListId);
            throw;
        }
    }

    private async Task<Task?> GetTaskByIdCoreAsync(int taskId, string userId)
    {
        try
        {
            Log.GettingTask(this.logger, taskId, userId);

            var entity = await this.context.Tasks
                .Include(t => t.TodoList)
                .FirstOrDefaultAsync(t => t.Id == taskId);

            if (entity == null)
            {
                Log.TaskNotFound(this.logger, taskId);
                return null;
            }

            var hasAccess = await this.todoListService.HasAccessAsync(entity.TodoListId, userId);
            if (!hasAccess)
            {
                Log.UserNoAccessToList(this.logger, userId, taskId);
                return null;
            }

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
            Log.ErrorGettingTask(this.logger, ex, taskId);
            throw;
        }
    }

    private async Task<Task> CreateTaskCoreAsync(
        int todoListId,
        string title,
        string? description,
        DateTime? dueDate,
        string userId)
    {
        try
        {
            var hasAccess = await this.todoListService.HasAccessAsync(todoListId, userId);
            if (!hasAccess)
            {
                throw new UnauthorizedAccessException($"User does not have access to list {todoListId}");
            }

            Log.CreatingTask(this.logger, todoListId, userId);

            var entity = new TaskEntity
            {
                TodoListId = todoListId,
                Title = title,
                Description = description,
                DueDate = dueDate,
                Status = TaskStatus.NotStarted,
                AssigneeId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

#pragma warning disable IDE0058
            this.context.Tasks.Add(entity);
            await this.context.SaveChangesAsync();
#pragma warning restore IDE0058

            Log.CreatedTask(this.logger, entity.Id, todoListId);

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
            Log.ErrorCreatingTask(this.logger, ex, todoListId);
            throw;
        }
    }

    private async Task<bool> UpdateTaskCoreAsync(
        int taskId,
        string title,
        string? description,
        DateTime? dueDate,
        TaskStatus status,
        string? assigneeId,
        string userId)
    {
        try
        {
            Log.UpdatingTask(this.logger, taskId, userId);

            var entity = await this.context.Tasks
                .Include(t => t.TodoList)
                .FirstOrDefaultAsync(t => t.Id == taskId);

            if (entity == null)
            {
                Log.TaskNotFound(this.logger, taskId);
                return false;
            }

            var hasAccess = entity.TodoList.OwnerId == userId;
            if (!hasAccess)
            {
                Log.UserNotOwner(this.logger, userId, entity.TodoListId);
                return false;
            }

            entity.Title = title;
            entity.Description = description;
            entity.DueDate = dueDate;
            entity.Status = status;
            entity.UpdatedAt = DateTime.UtcNow;

            if (!string.IsNullOrWhiteSpace(assigneeId))
            {
                entity.AssigneeId = assigneeId;
            }

#pragma warning disable IDE0058
            await this.context.SaveChangesAsync();
#pragma warning restore IDE0058

            Log.UpdatedTask(this.logger, taskId);
            return true;
        }
        catch (Exception ex)
        {
            Log.ErrorUpdatingTask(this.logger, ex, taskId);
            throw;
        }
    }

    private async Task<bool> DeleteTaskCoreAsync(int taskId, string userId)
    {
        try
        {
            Log.DeletingTask(this.logger, taskId, userId);

            var entity = await this.context.Tasks
                .Include(t => t.TodoList)
                .FirstOrDefaultAsync(t => t.Id == taskId);

            if (entity == null)
            {
                Log.TaskNotFound(this.logger, taskId);
                return false;
            }

            var isOwner = entity.TodoList.OwnerId == userId;
            if (!isOwner)
            {
                Log.UserNotOwner(this.logger, userId, entity.TodoListId);
                return false;
            }

#pragma warning disable IDE0058
            this.context.Tasks.Remove(entity);
            await this.context.SaveChangesAsync();
#pragma warning restore IDE0058

            Log.DeletedTask(this.logger, taskId);
            return true;
        }
        catch (Exception ex)
        {
            Log.ErrorDeletingTask(this.logger, ex, taskId);
            throw;
        }
    }

    /// <summary>
    /// High-performance logging methods using LoggerMessage delegates.
    /// </summary>
    private static partial class Log
    {
        [LoggerMessage(
            EventId = 2001,
            Level = LogLevel.Warning,
            Message = "User {UserId} does not have access to list {ListId}")]
        public static partial void UserNoAccessToList(
            ILogger logger,
            string userId,
            int listId);

        [LoggerMessage(
            EventId = 2002,
            Level = LogLevel.Information,
            Message = "Getting tasks for list {ListId}, page {PageNumber}")]
        public static partial void GettingTasks(
            ILogger logger,
            int listId,
            int pageNumber);

        [LoggerMessage(
            EventId = 2003,
            Level = LogLevel.Information,
            Message = "Retrieved {Count} tasks for list {ListId}")]
        public static partial void RetrievedTasks(
            ILogger logger,
            int count,
            int listId);

        [LoggerMessage(
            EventId = 2004,
            Level = LogLevel.Error,
            Message = "Error getting tasks for list {ListId}")]
        public static partial void ErrorGettingTasks(
            ILogger logger,
            Exception ex,
            int listId);

        [LoggerMessage(
            EventId = 2005,
            Level = LogLevel.Information,
            Message = "Getting task {TaskId} for user {UserId}")]
        public static partial void GettingTask(
            ILogger logger,
            int taskId,
            string userId);

        [LoggerMessage(
            EventId = 2006,
            Level = LogLevel.Warning,
            Message = "Task {TaskId} not found")]
        public static partial void TaskNotFound(
            ILogger logger,
            int taskId);

        [LoggerMessage(
            EventId = 2007,
            Level = LogLevel.Warning,
            Message = "User {UserId} does not have access to task {TaskId}")]
        public static partial void UserNoAccessToTask(
            ILogger logger,
            string userId,
            int taskId);

        [LoggerMessage(
            EventId = 2008,
            Level = LogLevel.Error,
            Message = "Error getting task {TaskId}")]
        public static partial void ErrorGettingTask(
            ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 2009,
            Level = LogLevel.Information,
            Message = "Creating task in list {ListId} for user {UserId}")]
        public static partial void CreatingTask(
            ILogger logger,
            int listId,
            string userId);

        [LoggerMessage(
            EventId = 2010,
            Level = LogLevel.Information,
            Message = "Created task {TaskId} in list {ListId}")]
        public static partial void CreatedTask(
            ILogger logger,
            int taskId,
            int listId);

        [LoggerMessage(
            EventId = 2011,
            Level = LogLevel.Error,
            Message = "Error creating task in list {ListId}")]
        public static partial void ErrorCreatingTask(
            ILogger logger,
            Exception ex,
            int listId);

        [LoggerMessage(
            EventId = 2012,
            Level = LogLevel.Information,
            Message = "Updating task {TaskId} for user {UserId}")]
        public static partial void UpdatingTask(
            ILogger logger,
            int taskId,
            string userId);

        [LoggerMessage(
            EventId = 2013,
            Level = LogLevel.Warning,
            Message = "User {UserId} is not the owner of list {ListId}")]
        public static partial void UserNotOwner(
            ILogger logger,
            string userId,
            int listId);

        [LoggerMessage(
            EventId = 2014,
            Level = LogLevel.Information,
            Message = "Updated task {TaskId}")]
        public static partial void UpdatedTask(
            ILogger logger,
            int taskId);

        [LoggerMessage(
            EventId = 2015,
            Level = LogLevel.Error,
            Message = "Error updating task {TaskId}")]
        public static partial void ErrorUpdatingTask(
            ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 2016,
            Level = LogLevel.Information,
            Message = "Deleting task {TaskId} for user {UserId}")]
        public static partial void DeletingTask(
            ILogger logger,
            int taskId,
            string userId);

        [LoggerMessage(
            EventId = 2017,
            Level = LogLevel.Information,
            Message = "Deleted task {TaskId}")]
        public static partial void DeletedTask(
            ILogger logger,
            int taskId);

        [LoggerMessage(
            EventId = 2018,
            Level = LogLevel.Error,
            Message = "Error deleting task {TaskId}")]
        public static partial void ErrorDeletingTask(
            ILogger logger,
            Exception ex,
            int taskId);
    }
}
