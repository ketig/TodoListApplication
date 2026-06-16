namespace TodoListApp.WebApp.Models;

/// <summary>
/// Model representing a comment from the Web API.
/// </summary>
#pragma warning disable CA1515
public class CommentWebApiModel
{
    /// <summary>
    /// Gets or sets the comment identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the comment text.
    /// </summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the task identifier.
    /// </summary>
    public int TaskId { get; set; }

    /// <summary>
    /// Gets or sets the user identifier who created the comment.
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the username of the comment author.
    /// </summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the date when the comment was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the date when the comment was last updated.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the current user can edit this comment.
    /// </summary>
    public bool CanEdit { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the current user can delete this comment.
    /// </summary>
    public bool CanDelete { get; set; }
}
