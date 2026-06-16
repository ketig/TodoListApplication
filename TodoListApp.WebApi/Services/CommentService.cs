namespace TodoListApp.WebApi.Services;

using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Contracts;
using TodoListApp.WebApi.Data;
using TodoListApp.WebApi.Models.DTOs;
using TodoListApp.WebApi.Models.Entities;

/// <summary>
/// Service for managing comments on tasks.
/// </summary>
#pragma warning disable CA1515
#pragma warning disable CA1812
internal sealed partial class CommentService : ICommentService
{
    private const string UserIdCannotBeNullOrEmptyMessage = "User ID cannot be null or empty.";
    private readonly TodoListDbContext context;
    private readonly ILogger<CommentService> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CommentService"/> class.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="logger">The logger.</param>
    public CommentService(TodoListDbContext context, ILogger<CommentService> logger)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public Task<List<CommentDto>> GetTaskCommentsAsync(int taskId, string userId)
    {
        if (taskId <= 0)
        {
            throw new ArgumentException("Task ID must be greater than 0.", nameof(taskId));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdCannotBeNullOrEmptyMessage, nameof(userId));
        }

        return this.GetTaskCommentsCoreAsync(taskId, userId);
    }

    /// <inheritdoc/>
    public Task<CommentDto?> GetCommentByIdAsync(int commentId, string userId)
    {
        if (commentId <= 0)
        {
            throw new ArgumentException("Comment ID must be greater than 0.", nameof(commentId));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdCannotBeNullOrEmptyMessage, nameof(userId));
        }

        return this.GetCommentByIdCoreAsync(commentId, userId);
    }

    /// <inheritdoc/>
    public Task<CommentDto> CreateCommentAsync(int taskId, string text, string userId)
    {
        if (taskId <= 0)
        {
            throw new ArgumentException("Task ID must be greater than 0.", nameof(taskId));
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Comment text cannot be null or empty.", nameof(text));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdCannotBeNullOrEmptyMessage, nameof(userId));
        }

        return this.CreateCommentCoreAsync(taskId, text, userId);
    }

    /// <inheritdoc/>
    public Task<CommentDto> UpdateCommentAsync(int commentId, string text, string userId)
    {
        if (commentId <= 0)
        {
            throw new ArgumentException("Comment ID must be greater than 0.", nameof(commentId));
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Comment text cannot be null or empty.", nameof(text));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdCannotBeNullOrEmptyMessage, nameof(userId));
        }

        return this.UpdateCommentCoreAsync(commentId, text, userId);
    }

    /// <inheritdoc/>
    public Task<bool> DeleteCommentAsync(int commentId, string userId)
    {
        if (commentId <= 0)
        {
            throw new ArgumentException("Comment ID must be greater than 0.", nameof(commentId));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdCannotBeNullOrEmptyMessage, nameof(userId));
        }

        return this.DeleteCommentCoreAsync(commentId, userId);
    }

    private async Task<List<CommentDto>> GetTaskCommentsCoreAsync(int taskId, string userId)
    {
        try
        {
            Log.GettingTaskComments(this.logger, taskId, userId);

            var task = await this.context.Tasks
                .Include(t => t.TodoList)
                .FirstOrDefaultAsync(t => t.Id == taskId) ?? throw new InvalidOperationException($"Task with ID {taskId} not found.");

            if (task.TodoList.OwnerId != userId && task.AssigneeId != userId)
            {
                throw new UnauthorizedAccessException($"User does not have access to task {taskId}.");
            }

            var comments = await this.context.Comments
                .Where(c => c.TaskId == taskId)
                .OrderBy(c => c.CreatedAt)
                .Select(c => new CommentDto
                {
                    Id = c.Id,
                    Text = c.Text,
                    TaskId = c.TaskId,
                    UserId = c.UserId,
                    UserName = c.UserId,
                    CreatedAt = c.CreatedAt,
                    UpdatedAt = c.UpdatedAt,
                    CanEdit = c.UserId == userId,
                    CanDelete = c.UserId == userId || task.TodoList.OwnerId == userId,
                })
                .ToListAsync();

            Log.RetrievedTaskComments(this.logger, comments.Count, taskId);

            return comments;
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Log.ErrorGettingTaskComments(this.logger, taskId, ex);
            throw;
        }
    }

    private async Task<CommentDto?> GetCommentByIdCoreAsync(int commentId, string userId)
    {
        try
        {
            var comment = await this.context.Comments
                .Include(c => c.Task)
                    .ThenInclude(t => t.TodoList)
                .FirstOrDefaultAsync(c => c.Id == commentId);

            if (comment == null)
            {
                return null;
            }

            if (comment.Task.TodoList.OwnerId != userId && comment.Task.AssigneeId != userId)
            {
                throw new UnauthorizedAccessException($"User does not have access to comment {commentId}.");
            }

            return new CommentDto
            {
                Id = comment.Id,
                Text = comment.Text,
                TaskId = comment.TaskId,
                UserId = comment.UserId,
                UserName = comment.UserId,
                CreatedAt = comment.CreatedAt,
                UpdatedAt = comment.UpdatedAt,
                CanEdit = comment.UserId == userId,
                CanDelete = comment.UserId == userId || comment.Task.TodoList.OwnerId == userId,
            };
        }
        catch (Exception ex)
        {
            Log.ErrorGettingComment(this.logger, commentId, ex);
            throw;
        }
    }

    private async Task<CommentDto> CreateCommentCoreAsync(int taskId, string text, string userId)
    {
        try
        {
            Log.CreatingComment(this.logger, taskId, userId);

            var task = await this.context.Tasks
                .Include(t => t.TodoList)
                .FirstOrDefaultAsync(t => t.Id == taskId) ?? throw new InvalidOperationException($"Task with ID {taskId} not found.");

            if (task.TodoList.OwnerId != userId && task.AssigneeId != userId)
            {
                throw new UnauthorizedAccessException($"User does not have access to task {taskId}.");
            }

            var comment = new CommentEntity
            {
                Text = text.Trim(),
                TaskId = taskId,
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
            };

#pragma warning disable IDE0058
            this.context.Comments.Add(comment);
            await this.context.SaveChangesAsync();
#pragma warning restore IDE0058

            Log.CommentCreated(this.logger, comment.Id, taskId);

            return new CommentDto
            {
                Id = comment.Id,
                Text = comment.Text,
                TaskId = comment.TaskId,
                UserId = comment.UserId,
                UserName = comment.UserId,
                CreatedAt = comment.CreatedAt,
                UpdatedAt = comment.UpdatedAt,
                CanEdit = true,
                CanDelete = true,
            };
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Log.ErrorCreatingComment(this.logger, taskId, ex);
            throw;
        }
    }

    private async Task<CommentDto> UpdateCommentCoreAsync(int commentId, string text, string userId)
    {
        try
        {
            Log.UpdatingComment(this.logger, commentId, userId);

            var comment = await this.context.Comments
                .Include(c => c.Task)
                    .ThenInclude(t => t.TodoList)
                .FirstOrDefaultAsync(c => c.Id == commentId) ?? throw new InvalidOperationException($"Comment with ID {commentId} not found.");

            if (comment.UserId != userId)
            {
                throw new UnauthorizedAccessException("You can only edit your own comments.");
            }

            comment.Text = text.Trim();
            comment.UpdatedAt = DateTime.UtcNow;

#pragma warning disable IDE0058
            await this.context.SaveChangesAsync();
#pragma warning restore IDE0058

            Log.CommentUpdated(this.logger, commentId);

            return new CommentDto
            {
                Id = comment.Id,
                Text = comment.Text,
                TaskId = comment.TaskId,
                UserId = comment.UserId,
                UserName = comment.UserId,
                CreatedAt = comment.CreatedAt,
                UpdatedAt = comment.UpdatedAt,
                CanEdit = true,
                CanDelete = true,
            };
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Log.ErrorUpdatingComment(this.logger, commentId, ex);
            throw;
        }
    }

    private async Task<bool> DeleteCommentCoreAsync(int commentId, string userId)
    {
        try
        {
            Log.DeletingComment(this.logger, commentId, userId);

            var comment = await this.context.Comments
                .Include(c => c.Task)
                    .ThenInclude(t => t.TodoList)
                .FirstOrDefaultAsync(c => c.Id == commentId);

            if (comment == null)
            {
                return false;
            }

            if (comment.UserId != userId && comment.Task.TodoList.OwnerId != userId)
            {
                throw new UnauthorizedAccessException("You can only delete your own comments or comments on your lists.");
            }

#pragma warning disable IDE0058
            this.context.Comments.Remove(comment);
            await this.context.SaveChangesAsync();
#pragma warning restore IDE0058

            Log.CommentDeleted(this.logger, commentId);

            return true;
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Log.ErrorDeletingComment(this.logger, commentId, ex);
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
            Message = "Getting comments for task {TaskId} by user {UserId}")]
        public static partial void GettingTaskComments(ILogger logger, int taskId, string userId);

        [LoggerMessage(
            EventId = 4002,
            Level = LogLevel.Information,
            Message = "Retrieved {Count} comments for task {TaskId}")]
        public static partial void RetrievedTaskComments(ILogger logger, int count, int taskId);

        [LoggerMessage(
            EventId = 4003,
            Level = LogLevel.Error,
            Message = "Error getting comments for task {TaskId}")]
        public static partial void ErrorGettingTaskComments(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 4004,
            Level = LogLevel.Error,
            Message = "Error getting comment {CommentId}")]
        public static partial void ErrorGettingComment(ILogger logger, int commentId, Exception ex);

        [LoggerMessage(
            EventId = 4005,
            Level = LogLevel.Information,
            Message = "Creating comment on task {TaskId} by user {UserId}")]
        public static partial void CreatingComment(ILogger logger, int taskId, string userId);

        [LoggerMessage(
            EventId = 4006,
            Level = LogLevel.Information,
            Message = "Comment {CommentId} created on task {TaskId}")]
        public static partial void CommentCreated(ILogger logger, int commentId, int taskId);

        [LoggerMessage(
            EventId = 4007,
            Level = LogLevel.Error,
            Message = "Error creating comment on task {TaskId}")]
        public static partial void ErrorCreatingComment(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 4008,
            Level = LogLevel.Information,
            Message = "Updating comment {CommentId} by user {UserId}")]
        public static partial void UpdatingComment(ILogger logger, int commentId, string userId);

        [LoggerMessage(
            EventId = 4009,
            Level = LogLevel.Information,
            Message = "Comment {CommentId} updated")]
        public static partial void CommentUpdated(ILogger logger, int commentId);

        [LoggerMessage(
            EventId = 4010,
            Level = LogLevel.Error,
            Message = "Error updating comment {CommentId}")]
        public static partial void ErrorUpdatingComment(ILogger logger, int commentId, Exception ex);

        [LoggerMessage(
            EventId = 4011,
            Level = LogLevel.Information,
            Message = "Deleting comment {CommentId} by user {UserId}")]
        public static partial void DeletingComment(ILogger logger, int commentId, string userId);

        [LoggerMessage(
            EventId = 4012,
            Level = LogLevel.Information,
            Message = "Comment {CommentId} deleted")]
        public static partial void CommentDeleted(ILogger logger, int commentId);

        [LoggerMessage(
            EventId = 4013,
            Level = LogLevel.Error,
            Message = "Error deleting comment {CommentId}")]
        public static partial void ErrorDeletingComment(ILogger logger, int commentId, Exception ex);
    }
}
