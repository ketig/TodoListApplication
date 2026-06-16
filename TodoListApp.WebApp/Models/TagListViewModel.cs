namespace TodoListApp.WebApp.Models;

using System.Collections.ObjectModel;

/// <summary>
/// View model for displaying all tags.
/// </summary>
#pragma warning disable CA1515
public class TagListViewModel
{
    /// <summary>
    /// Gets or sets the list of all tags.
    /// </summary>
#pragma warning disable CA2227
    public Collection<TagWebApiModel> Tags { get; set; } = new Collection<TagWebApiModel>();

    /// <summary>
    /// Gets or sets the total count of tags.
    /// </summary>
    public int TotalCount { get; set; }
}
