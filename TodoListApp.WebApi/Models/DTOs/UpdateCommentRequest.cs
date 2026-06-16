namespace TodoListApp.WebApi.Models.DTOs;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Request model for updating a comment.
/// </summary>
#pragma warning disable CA1515
public class UpdateCommentRequest
{
    /// <summary>
    /// Gets or sets the updated comment text.
    /// </summary>
    [Required(ErrorMessage = "Comment text is required.")]
    [StringLength(2000, MinimumLength = 1, ErrorMessage = "Comment must be between 1 and 2000 characters.")]
    public string Text { get; set; } = string.Empty;
}
