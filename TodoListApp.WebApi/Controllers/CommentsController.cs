namespace TodoListApp.WebApi.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Contracts;
using TodoListApp.WebApi.Models.DTOs;

/// <summary>
/// Controller for managing task comments.
/// </summary>
[Route("api/tasks/{taskId}/[controller]")]
[ApiController]
#pragma warning disable CA1515
public sealed partial class CommentsController : BaseApiController
{
    private const string TaskIdMustBeGreaterThanZeroMessage = "Task ID must be greater than 0.";
    private const string DatabaseErrorMessage = "A database error occurred.";
    private const string InvalidOperationMessage = "An operation error occurred.";
    private readonly ICommentService commentService;
    private readonly ILogger<CommentsController> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CommentsController"/> class.
    /// </summary>
    /// <param name="commentService">The comment service.</param>
    /// <param name="logger">The logger instance.</param>
    public CommentsController(ICommentService commentService, ILogger<CommentsController> logger)
    {
        this.commentService = commentService ?? throw new ArgumentNullException(nameof(commentService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets all comments for a specific task.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <returns>A list of comments.</returns>
    /// <response code="200">Returns the list of comments.</response>
    /// <response code="400">If the task ID is invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    /// <response code="403">If the user does not have access to the task.</response>
    /// <response code="404">If the task is not found.</response>
    /// <response code="500">If an internal server error occurs.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<CommentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public Task<ActionResult<List<CommentDto>>> GetTaskComments(int taskId)
    {
        var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            Log.UserIdNotFoundInClaims(this.logger);
            (userId, IActionResult? error) = this.GetCurrentUserIdOrUnauthorized();
            if (error != null)
            {
                return Task.FromResult<ActionResult<List<CommentDto>>>((ActionResult)error);
            }
        }

        if (taskId <= 0)
        {
            Log.InvalidTaskId(this.logger, taskId);
            return Task.FromResult<ActionResult<List<CommentDto>>>(this.BadRequest(TaskIdMustBeGreaterThanZeroMessage));
        }

        return this.GetTaskCommentsCoreAsync(taskId, userId!);
    }

    /// <summary>
    /// Creates a new comment on a task.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="request">The comment creation request.</param>
    /// <returns>The created comment.</returns>
    /// <response code="201">Returns the created comment.</response>
    /// <response code="400">If the request is invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    /// <response code="403">If the user does not have access to the task.</response>
    /// <response code="404">If the task is not found.</response>
    /// <response code="500">If an internal server error occurs.</response>
    [HttpPost]
    [ProducesResponseType(typeof(CommentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public Task<ActionResult<CommentDto>> CreateComment(int taskId, [FromBody] CreateCommentRequest request)
    {
        if (request == null)
        {
            return Task.FromResult<ActionResult<CommentDto>>(this.BadRequest("Request body is required."));
        }

        var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            Log.UserIdNotFoundInClaims(this.logger);
            (userId, IActionResult? error) = this.GetCurrentUserIdOrUnauthorized();
            if (error != null)
            {
                return Task.FromResult<ActionResult<CommentDto>>((ActionResult)error);
            }
        }

        if (!this.ModelState.IsValid)
        {
            return Task.FromResult<ActionResult<CommentDto>>(this.BadRequest(this.ModelState));
        }

        if (taskId <= 0)
        {
            Log.InvalidTaskId(this.logger, taskId);
            return Task.FromResult<ActionResult<CommentDto>>(this.BadRequest(TaskIdMustBeGreaterThanZeroMessage));
        }

        return this.CreateCommentCoreAsync(taskId, request, userId!);
    }

    /// <summary>
    /// Gets a specific comment by ID.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="id">The comment identifier.</param>
    /// <returns>The comment.</returns>
    /// <response code="200">Returns the comment.</response>
    /// <response code="400">If the IDs are invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    /// <response code="403">If the user does not have access.</response>
    /// <response code="404">If the comment is not found.</response>
    /// <response code="500">If an internal server error occurs.</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(CommentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public Task<ActionResult<CommentDto>> GetComment(int taskId, int id)
    {
        var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            Log.UserIdNotFoundInClaims(this.logger);
            (userId, IActionResult? error) = this.GetCurrentUserIdOrUnauthorized();
            if (error != null)
            {
                return Task.FromResult<ActionResult<CommentDto>>((ActionResult)error);
            }
        }

        if (taskId <= 0)
        {
            Log.InvalidTaskId(this.logger, taskId);
            return Task.FromResult<ActionResult<CommentDto>>(this.BadRequest(TaskIdMustBeGreaterThanZeroMessage));
        }

        if (id <= 0)
        {
            Log.InvalidCommentId(this.logger, id);
            return Task.FromResult<ActionResult<CommentDto>>(this.BadRequest("Comment ID must be greater than 0."));
        }

        return this.GetCommentCoreAsync(taskId, id, userId!);
    }

    /// <summary>
    /// Updates a comment.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="id">The comment identifier.</param>
    /// <param name="request">The update request.</param>
    /// <returns>The updated comment.</returns>
    /// <response code="200">Returns the updated comment.</response>
    /// <response code="400">If the request is invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    /// <response code="403">If the user is not the comment author.</response>
    /// <response code="404">If the comment is not found.</response>
    /// <response code="500">If an internal server error occurs.</response>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(CommentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public Task<ActionResult<CommentDto>> UpdateComment(int taskId, int id, [FromBody] UpdateCommentRequest request)
    {
        if (request == null)
        {
            return Task.FromResult<ActionResult<CommentDto>>(this.BadRequest("Request body is required."));
        }

        var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            Log.UserIdNotFoundInClaims(this.logger);
            (userId, IActionResult? error) = this.GetCurrentUserIdOrUnauthorized();
            if (error != null)
            {
                return Task.FromResult<ActionResult<CommentDto>>((ActionResult)error);
            }
        }

        if (!this.ModelState.IsValid)
        {
            return Task.FromResult<ActionResult<CommentDto>>(this.BadRequest(this.ModelState));
        }

        if (taskId <= 0)
        {
            Log.InvalidTaskId(this.logger, taskId);
            return Task.FromResult<ActionResult<CommentDto>>(this.BadRequest(TaskIdMustBeGreaterThanZeroMessage));
        }

        if (id <= 0)
        {
            Log.InvalidCommentId(this.logger, id);
            return Task.FromResult<ActionResult<CommentDto>>(this.BadRequest("Comment ID must be greater than 0."));
        }

        return this.UpdateCommentCoreAsync(taskId, id, request, userId!);
    }

    /// <summary>
    /// Deletes a comment.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="id">The comment identifier.</param>
    /// <returns>No content if successful.</returns>
    /// <response code="204">If the comment was deleted successfully.</response>
    /// <response code="400">If the IDs are invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    /// <response code="403">If the user cannot delete the comment.</response>
    /// <response code="404">If the comment is not found.</response>
    /// <response code="500">If an internal server error occurs.</response>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> DeleteComment(int taskId, int id)
    {
        var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            Log.UserIdNotFoundInClaims(this.logger);
            (userId, IActionResult? error) = this.GetCurrentUserIdOrUnauthorized();
            if (error != null)
            {
                return Task.FromResult(error);
            }
        }

        if (taskId <= 0)
        {
            Log.InvalidTaskId(this.logger, taskId);
            return Task.FromResult<IActionResult>(this.BadRequest(TaskIdMustBeGreaterThanZeroMessage));
        }

        if (id <= 0)
        {
            Log.InvalidCommentId(this.logger, id);
            return Task.FromResult<IActionResult>(this.BadRequest("Comment ID must be greater than 0."));
        }

        return this.DeleteCommentCoreAsync(taskId, id, userId!);
    }

    private async Task<ActionResult<CommentDto>> CreateCommentCoreAsync(int taskId, CreateCommentRequest request, string userId)
    {
        try
        {
            var comment = await this.commentService.CreateCommentAsync(taskId, request.Text, userId);
            Log.CommentCreated(this.logger, comment.Id, taskId);
            return this.CreatedAtAction(nameof(this.GetComment), new { taskId, id = comment.Id }, comment);
        }
        catch (UnauthorizedAccessException ex)
        {
            Log.UserDoesNotHaveAccessToTask(this.logger, taskId, ex);
            return this.StatusCode(403, "You don't have access to this task.");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
        {
            Log.TaskNotFound(this.logger, taskId, ex);
            return this.NotFound(ex.Message);
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgument(this.logger, ex);
            return this.BadRequest(ex.Message);
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseError(this.logger, ex);
            return this.StatusCode(500, DatabaseErrorMessage);
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperation(this.logger, ex);
            return this.StatusCode(500, InvalidOperationMessage);
        }
        catch (Exception ex)
        {
            Log.UnexpectedError(this.logger, ex);
            throw;
        }
    }

    private async Task<ActionResult<CommentDto>> GetCommentCoreAsync(int taskId, int id, string userId)
    {
        try
        {
            var comment = await this.commentService.GetCommentByIdAsync(id, userId);

            if (comment == null)
            {
                Log.CommentNotFound(this.logger, id);
                return this.NotFound($"Comment with ID {id} not found.");
            }

            if (comment.TaskId != taskId)
            {
                Log.CommentDoesNotBelongToTask(this.logger, id, taskId);
                return this.BadRequest($"Comment {id} does not belong to task {taskId}.");
            }

            return this.Ok(comment);
        }
        catch (UnauthorizedAccessException ex)
        {
            Log.UserDoesNotHaveAccessToComment(this.logger, id, ex);
            return this.StatusCode(403, "You don't have access to this comment.");
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgument(this.logger, ex);
            return this.BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperation(this.logger, ex);
            return this.StatusCode(500, InvalidOperationMessage);
        }
        catch (Exception ex)
        {
            Log.UnexpectedError(this.logger, ex);
            throw;
        }
    }

    private async Task<ActionResult<CommentDto>> UpdateCommentCoreAsync(int taskId, int id, UpdateCommentRequest request, string userId)
    {
        try
        {
            var comment = await this.commentService.UpdateCommentAsync(id, request.Text, userId);

            if (comment.TaskId != taskId)
            {
                Log.CommentDoesNotBelongToTask(this.logger, id, taskId);
                return this.BadRequest($"Comment {id} does not belong to task {taskId}.");
            }

            Log.CommentUpdated(this.logger, id);
            return this.Ok(comment);
        }
        catch (UnauthorizedAccessException ex)
        {
            Log.UserCannotEditComment(this.logger, id, ex);
            return this.StatusCode(403, "You can only edit your own comments.");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
        {
            Log.CommentNotFound(this.logger, id);
            return this.NotFound(ex.Message);
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgument(this.logger, ex);
            return this.BadRequest(ex.Message);
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseError(this.logger, ex);
            return this.StatusCode(500, DatabaseErrorMessage);
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperation(this.logger, ex);
            return this.StatusCode(500, InvalidOperationMessage);
        }
        catch (Exception ex)
        {
            Log.UnexpectedError(this.logger, ex);
            throw;
        }
    }

    private async Task<IActionResult> DeleteCommentCoreAsync(int taskId, int id, string userId)
    {
        try
        {
            var existingComment = await this.commentService.GetCommentByIdAsync(id, userId);
            if (existingComment == null)
            {
                Log.CommentNotFound(this.logger, id);
                return this.NotFound($"Comment with ID {id} not found.");
            }

            if (existingComment.TaskId != taskId)
            {
                Log.CommentDoesNotBelongToTask(this.logger, id, taskId);
                return this.BadRequest($"Comment {id} does not belong to task {taskId}.");
            }

            var deleted = await this.commentService.DeleteCommentAsync(id, userId);

            if (!deleted)
            {
                Log.CommentNotFound(this.logger, id);
                return this.NotFound($"Comment with ID {id} not found.");
            }

            Log.CommentDeleted(this.logger, id);
            return this.NoContent();
        }
        catch (UnauthorizedAccessException ex)
        {
            Log.UserCannotDeleteComment(this.logger, id, ex);
            return this.StatusCode(403, "You can only delete your own comments or comments on your lists.");
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgument(this.logger, ex);
            return this.BadRequest(ex.Message);
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseError(this.logger, ex);
            return this.StatusCode(500, DatabaseErrorMessage);
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperation(this.logger, ex);
            return this.StatusCode(500, InvalidOperationMessage);
        }
        catch (Exception ex)
        {
            Log.UnexpectedError(this.logger, ex);
            throw;
        }
    }

    private async Task<ActionResult<List<CommentDto>>> GetTaskCommentsCoreAsync(int taskId, string userId)
    {
        try
        {
            var comments = await this.commentService.GetTaskCommentsAsync(taskId, userId);
            Log.RetrievedComments(this.logger, comments.Count, taskId);
            return this.Ok(comments);
        }
        catch (UnauthorizedAccessException ex)
        {
            Log.UserDoesNotHaveAccessToTask(this.logger, taskId, ex);
            return this.StatusCode(403, "You don't have access to this task.");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
        {
            Log.TaskNotFound(this.logger, taskId, ex);
            return this.NotFound(ex.Message);
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgument(this.logger, ex);
            return this.BadRequest(ex.Message);
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseError(this.logger, ex);
            return this.StatusCode(500, DatabaseErrorMessage);
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperation(this.logger, ex);
            return this.StatusCode(500, InvalidOperationMessage);
        }
        catch (Exception ex)
        {
            Log.UnexpectedError(this.logger, ex);
            throw;
        }
    }

    /// <summary>
    /// High-performance logging methods using LoggerMessage delegates.
    /// </summary>
    private static partial class Log
    {
        [LoggerMessage(
            EventId = 5001,
            Level = LogLevel.Warning,
            Message = "User ID not found in claims")]
        public static partial void UserIdNotFoundInClaims(ILogger logger);

        [LoggerMessage(
            EventId = 5002,
            Level = LogLevel.Warning,
            Message = "Invalid task ID: {TaskId}")]
        public static partial void InvalidTaskId(ILogger logger, int taskId);

        [LoggerMessage(
            EventId = 5003,
            Level = LogLevel.Warning,
            Message = "Invalid comment ID: {CommentId}")]
        public static partial void InvalidCommentId(ILogger logger, int commentId);

        [LoggerMessage(
            EventId = 5004,
            Level = LogLevel.Information,
            Message = "Retrieved {Count} comments for task {TaskId}")]
        public static partial void RetrievedComments(ILogger logger, int count, int taskId);

        [LoggerMessage(
            EventId = 5005,
            Level = LogLevel.Warning,
            Message = "User does not have access to task {TaskId}")]
        public static partial void UserDoesNotHaveAccessToTask(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 5006,
            Level = LogLevel.Warning,
            Message = "Task {TaskId} not found")]
        public static partial void TaskNotFound(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 5007,
            Level = LogLevel.Warning,
            Message = "Invalid argument")]
        public static partial void InvalidArgument(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 5008,
            Level = LogLevel.Error,
            Message = "Database error")]
        public static partial void DatabaseError(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 5009,
            Level = LogLevel.Error,
            Message = "Unexpected error")]
        public static partial void UnexpectedError(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 5010,
            Level = LogLevel.Information,
            Message = "Comment {CommentId} created on task {TaskId}")]
        public static partial void CommentCreated(ILogger logger, int commentId, int taskId);

        [LoggerMessage(
            EventId = 5011,
            Level = LogLevel.Warning,
            Message = "Comment {CommentId} not found")]
        public static partial void CommentNotFound(ILogger logger, int commentId);

        [LoggerMessage(
            EventId = 5012,
            Level = LogLevel.Warning,
            Message = "User does not have access to comment {CommentId}")]
        public static partial void UserDoesNotHaveAccessToComment(ILogger logger, int commentId, Exception ex);

        [LoggerMessage(
            EventId = 5013,
            Level = LogLevel.Information,
            Message = "Comment {CommentId} updated")]
        public static partial void CommentUpdated(ILogger logger, int commentId);

        [LoggerMessage(
            EventId = 5014,
            Level = LogLevel.Warning,
            Message = "User cannot edit comment {CommentId}")]
        public static partial void UserCannotEditComment(ILogger logger, int commentId, Exception ex);

        [LoggerMessage(
            EventId = 5015,
            Level = LogLevel.Information,
            Message = "Comment {CommentId} deleted")]
        public static partial void CommentDeleted(ILogger logger, int commentId);

        [LoggerMessage(
            EventId = 5016,
            Level = LogLevel.Warning,
            Message = "User cannot delete comment {CommentId}")]
        public static partial void UserCannotDeleteComment(ILogger logger, int commentId, Exception ex);

        [LoggerMessage(
            EventId = 5017,
            Level = LogLevel.Error,
            Message = "Invalid operation error")]
        public static partial void InvalidOperation(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 5018,
            Level = LogLevel.Warning,
            Message = "Comment {CommentId} does not belong to task {TaskId}")]
        public static partial void CommentDoesNotBelongToTask(ILogger logger, int commentId, int taskId);
    }
}
