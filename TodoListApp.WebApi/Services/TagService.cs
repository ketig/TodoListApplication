namespace TodoListApp.WebApi.Services;

using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Contracts;
using TodoListApp.WebApi.Data;
using TodoListApp.WebApi.Models.DTOs;
using TodoListApp.WebApi.Models.Entities;

/// <summary>
/// Service for managing tags and task-tag associations.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
internal sealed partial class TagService : ITagService
{
    private const string UserIdMessage = "User ID cannot be null or empty.";
    private const string TaskIdMessage = "Task ID must be greater than 0.";
    private readonly TodoListDbContext context;
    private readonly ILogger<TagService> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TagService"/> class.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="logger">The logger instance.</param>
    public TagService(TodoListDbContext context, ILogger<TagService> logger)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets all tags accessible to the user with task counts.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>A list of tags with task counts.</returns>
    public Task<List<TagDto>> GetAllTagsAsync(string? userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdMessage, nameof(userId));
        }

        return this.GetAllTagsCoreAsync(userId);
    }

    /// <summary>
    /// Gets all tags associated with a specific task.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="userId">The user identifier (for access control).</param>
    /// <returns>A list of tags associated with the task.</returns>
    public Task<List<TagDto>> GetTaskTagsAsync(int taskId, string? userId)
    {
        if (taskId <= 0)
        {
            throw new ArgumentException(TaskIdMessage, nameof(taskId));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdMessage, nameof(userId));
        }

        return this.GetTaskTagsCoreAsync(taskId, userId);
    }

    /// <summary>
    /// Gets all tasks that have a specific tag.
    /// </summary>
    /// <param name="tagId">The tag identifier.</param>
    /// <param name="userId">The user identifier (for access control).</param>
    /// <returns>A list of tasks with the specified tag.</returns>
    public Task<List<TaskWithTagsDto>> GetTasksByTagAsync(int tagId, string? userId)
    {
        if (tagId <= 0)
        {
            throw new ArgumentException("Tag ID must be greater than 0.", nameof(tagId));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdMessage, nameof(userId));
        }

        return this.GetTasksByTagCoreAsync(tagId, userId);
    }

    /// <summary>
    /// Adds a tag to a task. Creates the tag if it doesn't exist.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="tagName">The tag name.</param>
    /// <param name="userId">The user identifier (for access control).</param>
    /// <returns>The added tag.</returns>
    public Task<TagDto> AddTagToTaskAsync(int taskId, string tagName, string? userId)
    {
        if (taskId <= 0)
        {
            throw new ArgumentException(TaskIdMessage, nameof(taskId));
        }

        if (string.IsNullOrWhiteSpace(tagName))
        {
            throw new ArgumentException("Tag name cannot be null or empty.", nameof(tagName));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdMessage, nameof(userId));
        }

        return this.AddTagToTaskCoreAsync(taskId, tagName, userId);
    }

    /// <summary>
    /// Removes a tag from a task.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="tagId">The tag identifier.</param>
    /// <param name="userId">The user identifier (for access control).</param>
    /// <returns>True if the tag was removed, false otherwise.</returns>
    public Task<bool> RemoveTagFromTaskAsync(int taskId, int tagId, string? userId)
    {
        if (taskId <= 0)
        {
            throw new ArgumentException(TaskIdMessage, nameof(taskId));
        }

        if (tagId <= 0)
        {
            throw new ArgumentException("Tag ID must be greater than 0.", nameof(tagId));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdMessage, nameof(userId));
        }

        return this.RemoveTagFromTaskCoreAsync(taskId, tagId, userId);
    }

    /// <summary>
    /// Checks if a user has access to a specific task (owner or editor).
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="userId">The user identifier.</param>
    /// <returns>True if the user has access, false otherwise.</returns>
    public Task<bool> UserHasAccessToTaskAsync(int taskId, string? userId)
    {
        if (taskId <= 0)
        {
            throw new ArgumentException(TaskIdMessage, nameof(taskId));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdMessage, nameof(userId));
        }

        return this.UserHasAccessToTaskCoreAsync(taskId, userId);
    }

    private async Task<bool> UserHasAccessToTaskCoreAsync(int taskId, string userId)
    {
        try
        {
            return await this.context.Tasks
                .AnyAsync(t => t.Id == taskId && t.TodoList.OwnerId == userId);
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorCheckingAccess(this.logger, taskId, ex);
            throw;
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperationCheckingAccess(this.logger, taskId, ex);
            throw;
        }
    }

    private async Task<List<TagDto>> GetAllTagsCoreAsync(string userId)
    {
        try
        {
            Log.GettingAllTags(this.logger, userId);

            var tags = await this.context.Tags
                .Where(tag => tag.TaskTags.Any(tt =>
                    tt.Task.TodoList.OwnerId == userId))

                // || tt.Task.TodoList.Editors.Any(e => e.UserId == userId)
                // || tt.Task.TodoList.Viewers.Any(v => v.UserId == userId)))
                .Select(tag => new TagDto
                {
                    Id = tag.Id,
                    Name = tag.Name,
                    TaskCount = tag.TaskTags.Count(tt =>
                        tt.Task.TodoList.OwnerId == userId),
                })
                .OrderBy(tag => tag.Name)
                .ToListAsync();

            Log.FoundTagsForUser(this.logger, tags.Count, userId);

            return tags;
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorGettingTags(this.logger, userId, ex);
            throw;
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperationGettingTags(this.logger, userId, ex);
            throw;
        }
    }

    private async Task<List<TaskWithTagsDto>> GetTasksByTagCoreAsync(int tagId, string userId)
    {
        try
        {
            Log.GettingTasksByTag(this.logger, tagId, userId);

            var tasks = await this.context.TaskTags
                .Where(tt => tt.TagId == tagId && tt.Task.TodoList.OwnerId == userId)
                .Include(tt => tt.Task)
                    .ThenInclude(t => t.TodoList)
                .Include(tt => tt.Task)
                    .ThenInclude(t => t.TaskTags)
                    .ThenInclude(tt => tt.Tag)
                .Select(tt => new TaskWithTagsDto
                {
                    Id = tt.Task.Id,
                    Title = tt.Task.Title,
                    Description = tt.Task.Description,
                    CreatedDate = tt.Task.CreatedAt,
                    DueDate = tt.Task.DueDate,
                    Status = tt.Task.Status.ToString(),
                    TodoListId = tt.Task.TodoListId,
                    TodoListTitle = tt.Task.TodoList.Title,
                    AssigneeId = tt.Task.AssigneeId,
                    AssigneeName = null,
                    IsOverdue = tt.Task.DueDate.HasValue &&
                                tt.Task.DueDate.Value < DateTime.Now &&
                                tt.Task.Status != TaskStatus.Completed,
                    Tags = new Collection<TagDto>(tt.Task.TaskTags.Select(taskTag => new TagDto
                    {
                        Id = taskTag.Tag.Id,
                        Name = taskTag.Tag.Name,
                        TaskCount = taskTag.Tag.TaskTags.Count,
                    }).ToList()),
                })
                .OrderByDescending(t => t.CreatedDate)
                .ToListAsync();

            Log.FoundTasksForTag(this.logger, tasks.Count, tagId);

            return tasks;
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorGettingTasksByTag(this.logger, tagId, ex);
            throw;
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperationGettingTasksByTag(this.logger, tagId, ex);
            throw;
        }
    }

    private async Task<bool> RemoveTagFromTaskCoreAsync(int taskId, int tagId, string userId)
    {
        try
        {
            Log.RemovingTagFromTask(this.logger, tagId, taskId, userId);

            var task = await this.context.Tasks
                .Include(t => t.TodoList)
                .FirstOrDefaultAsync(t => t.Id == taskId) ?? throw new InvalidOperationException($"Task with ID {taskId} not found.");

            if (task.TodoList.OwnerId != userId)
            {
                Log.UserDoesNotHavePermissionToRemoveTags(this.logger, userId, taskId);
                throw new UnauthorizedAccessException($"User does not have permission to modify task {taskId}.");
            }

            var taskTag = await this.context.TaskTags
                .FirstOrDefaultAsync(tt => tt.TaskId == taskId && tt.TagId == tagId);

            if (taskTag == null)
            {
                Log.TagNotAssociatedWithTask(this.logger, tagId, taskId);
                return false;
            }

#pragma warning disable IDE0058
            this.context.TaskTags.Remove(taskTag);
            await this.context.SaveChangesAsync();
#pragma warning restore IDE0058

            Log.SuccessfullyRemovedTag(this.logger, tagId, taskId);

            return true;
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorRemovingTag(this.logger, taskId, ex);
            throw;
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperationRemovingTag(this.logger, taskId, ex);
            throw;
        }
    }

    private async Task<TagDto> AddTagToTaskCoreAsync(int taskId, string tagName, string userId)
    {
        try
        {
            Log.AddingTagToTask(this.logger, tagName, taskId, userId);

            var task = await this.context.Tasks
                .Include(t => t.TodoList)
                .FirstOrDefaultAsync(t => t.Id == taskId) ?? throw new InvalidOperationException($"Task with ID {taskId} not found.");

            if (task.TodoList.OwnerId != userId)
            {
                Log.UserDoesNotHavePermissionToAddTags(this.logger, userId, taskId);
                throw new UnauthorizedAccessException($"User does not have permission to modify task {taskId}.");
            }

            var normalizedTagName = tagName.Trim();
            var tag = await this.context.Tags
                .FirstOrDefaultAsync(t => t.Name == normalizedTagName);

            if (tag == null)
            {
                tag = new TagEntity { Name = normalizedTagName };
#pragma warning disable IDE0058
                this.context.Tags.Add(tag);
                await this.context.SaveChangesAsync();
#pragma warning restore IDE0058

                Log.CreatedNewTag(this.logger, normalizedTagName, tag.Id);
            }

            var existingAssociation = await this.context.TaskTags
                .AnyAsync(tt => tt.TaskId == taskId && tt.TagId == tag.Id);

            if (existingAssociation)
            {
                Log.TagAlreadyAssociated(this.logger, tagName, taskId);
                return new TagDto
                {
                    Id = tag.Id,
                    Name = tag.Name,
                    TaskCount = await this.context.TaskTags.CountAsync(tt => tt.TagId == tag.Id),
                };
            }

            var taskTag = new TaskTagEntity
            {
                TaskId = taskId,
                TagId = tag.Id,
            };

#pragma warning disable IDE0058
            this.context.TaskTags.Add(taskTag);
            await this.context.SaveChangesAsync();
#pragma warning restore IDE0058

            Log.SuccessfullyAddedTag(this.logger, tagName, taskId);

            return new TagDto
            {
                Id = tag.Id,
                Name = tag.Name,
                TaskCount = await this.context.TaskTags.CountAsync(tt => tt.TagId == tag.Id),
            };
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorAddingTag(this.logger, taskId, ex);
            throw;
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperationAddingTag(this.logger, taskId, ex);
            throw;
        }
    }

    private async Task<List<TagDto>> GetTaskTagsCoreAsync(int taskId, string userId)
    {
        try
        {
            Log.GettingTaskTags(this.logger, taskId, userId);

            var hasAccess = await this.UserHasAccessToTaskAsync(taskId, userId);
            if (!hasAccess)
            {
                Log.UserDoesNotHaveAccessToTask(this.logger, userId, taskId);
                throw new UnauthorizedAccessException($"User does not have access to task {taskId}.");
            }

            var tags = await this.context.TaskTags
                .Where(tt => tt.TaskId == taskId)
                .Select(tt => new TagDto
                {
                    Id = tt.Tag.Id,
                    Name = tt.Tag.Name,
                    TaskCount = tt.Tag.TaskTags.Count,
                })
                .OrderBy(tag => tag.Name)
                .ToListAsync();

            Log.FoundTagsForTask(this.logger, tags.Count, taskId);

            return tags;
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorGettingTaskTags(this.logger, taskId, ex);
            throw;
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperationGettingTaskTags(this.logger, taskId, ex);
            throw;
        }
    }

    /// <summary>
    /// High-performance logging using LoggerMessage source generator.
    /// </summary>
    private static partial class Log
    {
        [LoggerMessage(
            EventId = 7001,
            Level = LogLevel.Information,
            Message = "Getting all tags for user {userId}")]
        public static partial void GettingAllTags(ILogger logger, string userId);

        [LoggerMessage(
            EventId = 7002,
            Level = LogLevel.Information,
            Message = "Found {count} tags for user {userId}")]
        public static partial void FoundTagsForUser(ILogger logger, int count, string userId);

        [LoggerMessage(
            EventId = 7003,
            Level = LogLevel.Error,
            Message = "Database error while getting tags for user {userId}")]
        public static partial void DatabaseErrorGettingTags(ILogger logger, string userId, Exception ex);

        [LoggerMessage(
            EventId = 7004,
            Level = LogLevel.Error,
            Message = "Invalid operation while getting tags for user {userId}")]
        public static partial void InvalidOperationGettingTags(ILogger logger, string userId, Exception ex);

        [LoggerMessage(
            EventId = 7010,
            Level = LogLevel.Information,
            Message = "Getting tags for task {taskId} and user {userId}")]
        public static partial void GettingTaskTags(ILogger logger, int taskId, string userId);

        [LoggerMessage(
            EventId = 7011,
            Level = LogLevel.Warning,
            Message = "User {userId} does not have access to task {taskId}")]
        public static partial void UserDoesNotHaveAccessToTask(ILogger logger, string userId, int taskId);

        [LoggerMessage(
            EventId = 7012,
            Level = LogLevel.Information,
            Message = "Found {count} tags for task {taskId}")]
        public static partial void FoundTagsForTask(ILogger logger, int count, int taskId);

        [LoggerMessage(
            EventId = 7013,
            Level = LogLevel.Error,
            Message = "Database error while getting tags for task {taskId}")]
        public static partial void DatabaseErrorGettingTaskTags(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 7014,
            Level = LogLevel.Error,
            Message = "Invalid operation while getting tags for task {taskId}")]
        public static partial void InvalidOperationGettingTaskTags(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 7020,
            Level = LogLevel.Information,
            Message = "Getting tasks for tag {tagId} and user {userId}")]
        public static partial void GettingTasksByTag(ILogger logger, int tagId, string userId);

        [LoggerMessage(
            EventId = 7021,
            Level = LogLevel.Information,
            Message = "Found {count} tasks for tag {tagId}")]
        public static partial void FoundTasksForTag(ILogger logger, int count, int tagId);

        [LoggerMessage(
            EventId = 7022,
            Level = LogLevel.Error,
            Message = "Database error while getting tasks for tag {tagId}")]
        public static partial void DatabaseErrorGettingTasksByTag(ILogger logger, int tagId, Exception ex);

        [LoggerMessage(
            EventId = 7023,
            Level = LogLevel.Error,
            Message = "Invalid operation while getting tasks for tag {tagId}")]
        public static partial void InvalidOperationGettingTasksByTag(ILogger logger, int tagId, Exception ex);

        [LoggerMessage(
            EventId = 7030,
            Level = LogLevel.Information,
            Message = "Adding tag '{tagName}' to task {taskId} for user {userId}")]
        public static partial void AddingTagToTask(ILogger logger, string tagName, int taskId, string userId);

        [LoggerMessage(
            EventId = 7031,
            Level = LogLevel.Warning,
            Message = "User {userId} does not have permission to add tags to task {taskId}")]
        public static partial void UserDoesNotHavePermissionToAddTags(ILogger logger, string userId, int taskId);

        [LoggerMessage(
            EventId = 7032,
            Level = LogLevel.Information,
            Message = "Created new tag '{tagName}' with ID {tagId}")]
        public static partial void CreatedNewTag(ILogger logger, string tagName, int tagId);

        [LoggerMessage(
            EventId = 7033,
            Level = LogLevel.Information,
            Message = "Tag '{tagName}' is already associated with task {taskId}")]
        public static partial void TagAlreadyAssociated(ILogger logger, string tagName, int taskId);

        [LoggerMessage(
            EventId = 7034,
            Level = LogLevel.Information,
            Message = "Successfully added tag '{tagName}' to task {taskId}")]
        public static partial void SuccessfullyAddedTag(ILogger logger, string tagName, int taskId);

        [LoggerMessage(
            EventId = 7035,
            Level = LogLevel.Error,
            Message = "Database error while adding tag to task {taskId}")]
        public static partial void DatabaseErrorAddingTag(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 7036,
            Level = LogLevel.Error,
            Message = "Invalid operation while adding tag to task {taskId}")]
        public static partial void InvalidOperationAddingTag(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 7040,
            Level = LogLevel.Information,
            Message = "Removing tag {tagId} from task {taskId} for user {userId}")]
        public static partial void RemovingTagFromTask(ILogger logger, int tagId, int taskId, string userId);

        [LoggerMessage(
            EventId = 7041,
            Level = LogLevel.Warning,
            Message = "User {userId} does not have permission to remove tags from task {taskId}")]
        public static partial void UserDoesNotHavePermissionToRemoveTags(ILogger logger, string userId, int taskId);

        [LoggerMessage(
            EventId = 7042,
            Level = LogLevel.Warning,
            Message = "Tag {tagId} is not associated with task {taskId}")]
        public static partial void TagNotAssociatedWithTask(ILogger logger, int tagId, int taskId);

        [LoggerMessage(
            EventId = 7043,
            Level = LogLevel.Information,
            Message = "Successfully removed tag {tagId} from task {taskId}")]
        public static partial void SuccessfullyRemovedTag(ILogger logger, int tagId, int taskId);

        [LoggerMessage(
            EventId = 7044,
            Level = LogLevel.Error,
            Message = "Database error while removing tag from task {taskId}")]
        public static partial void DatabaseErrorRemovingTag(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 7045,
            Level = LogLevel.Error,
            Message = "Invalid operation while removing tag from task {taskId}")]
        public static partial void InvalidOperationRemovingTag(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 7050,
            Level = LogLevel.Error,
            Message = "Database error while checking access for task {taskId}")]
        public static partial void DatabaseErrorCheckingAccess(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 7051,
            Level = LogLevel.Error,
            Message = "Invalid operation while checking access for task {taskId}")]
        public static partial void InvalidOperationCheckingAccess(ILogger logger, int taskId, Exception ex);
    }
}
