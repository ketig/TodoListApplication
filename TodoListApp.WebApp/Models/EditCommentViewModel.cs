namespace TodoListApp.WebApp.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// View model for editing a comment.
/// </summary>
#pragma warning disable CA1515
public class EditCommentViewModel
{
    /// <summary>
    /// Gets or sets the comment identifier.
    /// </summary>
    [Required]
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the task identifier.
    /// </summary>
    [Required]
    public int TaskId { get; set; }

    /// <summary>
    /// Gets or sets the comment text.
    /// </summary>
    [Required(ErrorMessage = "Comment text is required.")]
    [StringLength(2000, MinimumLength = 1, ErrorMessage = "Comment must be between 1 and 2000 characters.")]
    [Display(Name = "Comment")]
    public string Text { get; set; } = string.Empty;
}
