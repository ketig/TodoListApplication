namespace TodoListApp.WebApp.Models;

/// <summary>
/// Model representing search criteria for tasks.
/// </summary>
#pragma warning disable CA1515
public class TaskSearchCriteria
{
    /// <summary>
    /// Gets or sets the search text to match against task titles.
    /// </summary>
    public string? SearchText { get; set; }

    /// <summary>
    /// Gets or sets the start date for filtering by creation date.
    /// </summary>
    public DateTime? CreatedDateFrom { get; set; }

    /// <summary>
    /// Gets or sets the end date for filtering by creation date.
    /// </summary>
    public DateTime? CreatedDateTo { get; set; }

    /// <summary>
    /// Gets or sets the start date for filtering by due date.
    /// </summary>
    public DateTime? DueDateFrom { get; set; }

    /// <summary>
    /// Gets or sets the end date for filtering by due date.
    /// </summary>
    public DateTime? DueDateTo { get; set; }

    /// <summary>
    /// Gets or sets the page number for pagination.
    /// </summary>
    public int Page { get; set; } = 1;

    /// <summary>
    /// Gets or sets the page size for pagination.
    /// </summary>
    public int PageSize { get; set; } = 20;
}
