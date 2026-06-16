namespace TodoListApp.WebApi.Models.Entities;

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Represents a comment on a task.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
#pragma warning disable CA1852
internal class CommentEntity
{
    /// <summary>
    /// Gets or sets the comment identifier.
    /// </summary>
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the comment text.
    /// </summary>
    [Required]
    [StringLength(2000)]
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the task identifier this comment belongs to.
    /// </summary>
    [Required]
    public int TaskId { get; set; }

    /// <summary>
    /// Gets or sets the user identifier who created the comment.
    /// </summary>
    [Required]
    [StringLength(450)]
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the date and time when the comment was created.
    /// </summary>
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the date and time when the comment was last updated.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Gets or sets the navigation property to the task.
    /// </summary>
    [ForeignKey(nameof(TaskId))]
    public virtual TaskEntity Task { get; set; } = null!;
}
