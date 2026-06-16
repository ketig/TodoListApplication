namespace TodoListApp.WebApp.Models;

using System.Collections.ObjectModel;

/// <summary>
/// View model for task tags.
/// </summary>
#pragma warning disable CA1515
public class TaskTagViewModel
{
    /// <summary>
    /// Gets or sets the task identifier.
    /// </summary>
    public int TaskId { get; set; }

    /// <summary>
    /// Gets or sets the to-do list identifier.
    /// </summary>
    public int TodoListId { get; set; }

    /// <summary>
    /// Gets or sets the task title.
    /// </summary>
    public string TaskTitle { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the list of tags associated with the task.
    /// </summary>
#pragma warning disable CA2227
    public Collection<TagWebApiModel> Tags { get; set; } = new Collection<TagWebApiModel>();

    /// <summary>
    /// Gets or sets the list of available tags (for dropdown/selection).
    /// </summary>
    public Collection<TagWebApiModel> AvailableTags { get; set; } = new Collection<TagWebApiModel>();
}
