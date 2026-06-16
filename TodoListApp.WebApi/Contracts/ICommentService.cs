namespace TodoListApp.WebApi.Contracts;

using TodoListApp.WebApi.Models.DTOs;

/// <summary>
/// Service interface for managing comments.
/// </summary>
#pragma warning disable CA1515
public interface ICommentService
{
    /// <summary>
    /// Gets all comments for a specific task.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="userId">The current user identifier.</param>
    /// <returns>A list of comments for the task.</returns>
    Task<List<CommentDto>> GetTaskCommentsAsync(int taskId, string userId);

    /// <summary>
    /// Gets a specific comment by ID.
    /// </summary>
    /// <param name="commentId">The comment identifier.</param>
    /// <param name="userId">The current user identifier.</param>
    /// <returns>The comment if found and accessible.</returns>
    Task<CommentDto?> GetCommentByIdAsync(int commentId, string userId);

    /// <summary>
    /// Creates a new comment on a task.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="text">The comment text.</param>
    /// <param name="userId">The user identifier.</param>
    /// <returns>The created comment.</returns>
    Task<CommentDto> CreateCommentAsync(int taskId, string text, string userId);

    /// <summary>
    /// Updates an existing comment.
    /// </summary>
    /// <param name="commentId">The comment identifier.</param>
    /// <param name="text">The updated comment text.</param>
    /// <param name="userId">The user identifier.</param>
    /// <returns>The updated comment.</returns>
    Task<CommentDto> UpdateCommentAsync(int commentId, string text, string userId);

    /// <summary>
    /// Deletes a comment.
    /// </summary>
    /// <param name="commentId">The comment identifier.</param>
    /// <param name="userId">The user identifier.</param>
    /// <returns>True if deleted successfully.</returns>
    Task<bool> DeleteCommentAsync(int commentId, string userId);
}
