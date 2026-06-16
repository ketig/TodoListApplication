namespace TodoListApp.WebApp.Models;

using System.Collections.ObjectModel;
using TodoListApp.WebApp.Services;

/// <summary>
/// View model for tasks filtered by a specific tag.
/// </summary>
#pragma warning disable CA1515
public class TaggedTasksViewModel
#pragma warning restore CA1515
{
    /// <summary>
    /// Gets or sets the tag being filtered by.
    /// </summary>
    public TagWebApiModel Tag { get; set; } = new TagWebApiModel();

    /// <summary>
    /// Gets or sets the list of tasks with this tag.
    /// </summary>
#pragma warning disable CA2227
    public Collection<TodoTask> Tasks { get; set; } = new Collection<TodoTask>();

    /// <summary>
    /// Gets or sets the total count of tasks.
    /// </summary>
    public int TotalCount { get; set; }
}
