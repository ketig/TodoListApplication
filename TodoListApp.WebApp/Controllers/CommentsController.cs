namespace TodoListApp.WebApp.Controllers;

using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApp.Contracts;
using TodoListApp.WebApp.Models;

/// <summary>
/// Controller for managing comments.
/// </summary>
#pragma warning disable CA1515
public partial class CommentsController : Controller
{
    private readonly ITodoListWebApiService todoListService;
    private readonly ILogger<CommentsController> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CommentsController"/> class.
    /// </summary>
    /// <param name="todoListService">The to-do list web API service.</param>
    /// <param name="logger">The logger.</param>
    public CommentsController(
        ITodoListWebApiService todoListService,
        ILogger<CommentsController> logger)
    {
        this.todoListService = todoListService ?? throw new ArgumentNullException(nameof(todoListService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Creates a new comment (AJAX).
    /// </summary>
    /// <param name="model">The create comment model.</param>
    /// <returns>JSON result with the created comment.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromForm] CreateCommentViewModel model)
    {
        // Validate model is not null
        if (model == null)
        {
            return this.Json(new { success = false, message = "Request data is required." });
        }

        if (!this.ModelState.IsValid)
        {
            return this.Json(new { success = false, message = "Invalid comment data." });
        }

        try
        {
            var comment = await this.todoListService.CreateCommentAsync(0, model.TaskId, model.Text);

            if (comment == null)
            {
                Log.FailedToCreateComment(this.logger, model.TaskId);
                return this.Json(new { success = false, message = "Failed to create comment." });
            }

            Log.CommentCreatedSuccessfully(this.logger, comment.Id, model.TaskId);
            return this.Json(new
            {
                success = true,
                comment = new
                {
                    comment.Id,
                    comment.Text,
                    comment.UserName,
                    comment.CreatedAt,
                    comment.CanEdit,
                    comment.CanDelete,
                },
            });
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorCreatingComment(this.logger, model.TaskId, ex);
            return this.Json(new { success = false, message = "Unable to connect to the server. Please try again." });
        }
        catch (InvalidOperationException ex)
        {
            Log.ServiceErrorCreatingComment(this.logger, model.TaskId, ex);
            return this.Json(new { success = false, message = "An error occurred while creating the comment." });
        }
        catch (Exception ex)
        {
            Log.UnexpectedErrorCreatingComment(this.logger, model.TaskId, ex);
            throw;
        }
    }

    /// <summary>
    /// Updates a comment (AJAX).
    /// </summary>
    /// <param name="model">The edit comment model.</param>
    /// <returns>JSON result with the updated comment.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update([FromForm] EditCommentViewModel model)
    {
        // Validate model is not null
        if (model == null)
        {
            return this.Json(new { success = false, message = "Request data is required." });
        }

        if (!this.ModelState.IsValid)
        {
            return this.Json(new { success = false, message = "Invalid comment data." });
        }

        try
        {
            var comment = await this.todoListService.UpdateCommentAsync(0, model.TaskId, model.Id, model.Text);

            if (comment == null)
            {
                Log.FailedToUpdateComment(this.logger, model.Id);
                return this.Json(new { success = false, message = "Failed to update comment." });
            }

            Log.CommentUpdatedSuccessfully(this.logger, model.Id);
            return this.Json(new
            {
                success = true,
                comment = new
                {
                    comment.Id,
                    comment.Text,
                    comment.UpdatedAt,
                },
            });
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorUpdatingComment(this.logger, model.Id, ex);
            return this.Json(new { success = false, message = "Unable to connect to the server. Please try again." });
        }
        catch (InvalidOperationException ex)
        {
            Log.ServiceErrorUpdatingComment(this.logger, model.Id, ex);
            return this.Json(new { success = false, message = "An error occurred while updating the comment." });
        }
        catch (Exception ex)
        {
            Log.UnexpectedErrorUpdatingComment(this.logger, model.Id, ex);
            throw;
        }
    }

    /// <summary>
    /// Deletes a comment (AJAX).
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="id">The comment identifier.</param>
    /// <returns>JSON result.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int taskId, int id)
    {
        if (taskId <= 0)
        {
            return this.Json(new { success = false, message = "Invalid task ID." });
        }

        if (id <= 0)
        {
            return this.Json(new { success = false, message = "Invalid comment ID." });
        }

        try
        {
            var success = await this.todoListService.DeleteCommentAsync(0, taskId, id);

            if (success)
            {
                Log.CommentDeletedSuccessfully(this.logger, id, taskId);
                return this.Json(new { success = true });
            }
            else
            {
                Log.FailedToDeleteComment(this.logger, id);
                return this.Json(new { success = false, message = "Failed to delete comment." });
            }
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorDeletingComment(this.logger, id, ex);
            return this.Json(new { success = false, message = "Unable to connect to the server. Please try again." });
        }
        catch (InvalidOperationException ex)
        {
            Log.ServiceErrorDeletingComment(this.logger, id, ex);
            return this.Json(new { success = false, message = "An error occurred while deleting the comment." });
        }
        catch (Exception ex)
        {
            Log.UnexpectedErrorDeletingComment(this.logger, id, ex);
            throw;
        }
    }

    /// <summary>
    /// High-performance logging methods using LoggerMessage delegates.
    /// </summary>
    private static partial class Log
    {
        // Create Comment Logs
        [LoggerMessage(
            EventId = 8001,
            Level = LogLevel.Warning,
            Message = "Failed to create comment on task {TaskId}")]
        public static partial void FailedToCreateComment(ILogger logger, int taskId);

        [LoggerMessage(
            EventId = 8002,
            Level = LogLevel.Information,
            Message = "Comment {CommentId} created successfully on task {TaskId}")]
        public static partial void CommentCreatedSuccessfully(ILogger logger, int commentId, int taskId);

        [LoggerMessage(
            EventId = 8003,
            Level = LogLevel.Error,
            Message = "HTTP error creating comment on task {TaskId}")]
        public static partial void HttpErrorCreatingComment(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 8004,
            Level = LogLevel.Error,
            Message = "Service error creating comment on task {TaskId}")]
        public static partial void ServiceErrorCreatingComment(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 8005,
            Level = LogLevel.Error,
            Message = "Unexpected error creating comment on task {TaskId}")]
        public static partial void UnexpectedErrorCreatingComment(ILogger logger, int taskId, Exception ex);

        // Update Comment Logs
        [LoggerMessage(
            EventId = 8006,
            Level = LogLevel.Warning,
            Message = "Failed to update comment {CommentId}")]
        public static partial void FailedToUpdateComment(ILogger logger, int commentId);

        [LoggerMessage(
            EventId = 8007,
            Level = LogLevel.Information,
            Message = "Comment {CommentId} updated successfully")]
        public static partial void CommentUpdatedSuccessfully(ILogger logger, int commentId);

        [LoggerMessage(
            EventId = 8008,
            Level = LogLevel.Error,
            Message = "HTTP error updating comment {CommentId}")]
        public static partial void HttpErrorUpdatingComment(ILogger logger, int commentId, Exception ex);

        [LoggerMessage(
            EventId = 8009,
            Level = LogLevel.Error,
            Message = "Service error updating comment {CommentId}")]
        public static partial void ServiceErrorUpdatingComment(ILogger logger, int commentId, Exception ex);

        [LoggerMessage(
            EventId = 8010,
            Level = LogLevel.Error,
            Message = "Unexpected error updating comment {CommentId}")]
        public static partial void UnexpectedErrorUpdatingComment(ILogger logger, int commentId, Exception ex);

        // Delete Comment Logs
        [LoggerMessage(
            EventId = 8011,
            Level = LogLevel.Warning,
            Message = "Failed to delete comment {CommentId}")]
        public static partial void FailedToDeleteComment(ILogger logger, int commentId);

        [LoggerMessage(
            EventId = 8012,
            Level = LogLevel.Information,
            Message = "Comment {CommentId} deleted successfully from task {TaskId}")]
        public static partial void CommentDeletedSuccessfully(ILogger logger, int commentId, int taskId);

        [LoggerMessage(
            EventId = 8013,
            Level = LogLevel.Error,
            Message = "HTTP error deleting comment {CommentId}")]
        public static partial void HttpErrorDeletingComment(ILogger logger, int commentId, Exception ex);

        [LoggerMessage(
            EventId = 8014,
            Level = LogLevel.Error,
            Message = "Service error deleting comment {CommentId}")]
        public static partial void ServiceErrorDeletingComment(ILogger logger, int commentId, Exception ex);

        [LoggerMessage(
            EventId = 8015,
            Level = LogLevel.Error,
            Message = "Unexpected error deleting comment {CommentId}")]
        public static partial void UnexpectedErrorDeletingComment(ILogger logger, int commentId, Exception ex);
    }
}
