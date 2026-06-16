namespace TodoListApp.WebApp.Models;

using System.Collections.ObjectModel;

/// <summary>
/// View model for displaying task search results.
/// </summary>
#pragma warning disable CA1515
public class TaskSearchResultViewModel
{
    /// <summary>
    /// Gets or sets the search criteria used.
    /// </summary>
    public TaskSearchCriteria SearchCriteria { get; set; } = new TaskSearchCriteria();

    /// <summary>
    /// Gets or sets the list of tasks matching the search criteria.
    /// </summary>
#pragma warning disable CA2227
    public Collection<TaskSearchWebApiModel> Tasks { get; set; } = new Collection<TaskSearchWebApiModel>();
#pragma warning restore CA2227

    /// <summary>
    /// Gets or sets the total number of tasks matching the search criteria.
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// Gets or sets the current page number.
    /// </summary>
    public int CurrentPage { get; set; }

    /// <summary>
    /// Gets or sets the total number of pages.
    /// </summary>
    public int TotalPages { get; set; }

    /// <summary>
    /// Gets a value indicating whether there is a previous page.
    /// </summary>
    public bool HasPreviousPage => this.CurrentPage > 1;

    /// <summary>
    /// Gets a value indicating whether there is a next page.
    /// </summary>
    public bool HasNextPage => this.CurrentPage < this.TotalPages;
}
