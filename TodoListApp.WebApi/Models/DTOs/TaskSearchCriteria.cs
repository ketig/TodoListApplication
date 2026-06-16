namespace TodoListApp.WebApi.Models.DTOs;

using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Represents search criteria for filtering tasks.
/// </summary>
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed class TaskSearchCriteria
{
    /// <summary>
    /// Gets or sets the search text to find in task titles.
    /// </summary>
    public string? SearchText { get; set; }

    /// <summary>
    /// Gets or sets the task creation date filter (from date).
    /// </summary>
    public DateTime? CreatedFrom { get; set; }

    /// <summary>
    /// Gets or sets the task creation date filter (to date).
    /// </summary>
    public DateTime? CreatedTo { get; set; }

    /// <summary>
    /// Gets or sets the task due date filter (from date).
    /// </summary>
    public DateTime? DueFrom { get; set; }

    /// <summary>
    /// Gets or sets the task due date filter (to date).
    /// </summary>
    public DateTime? DueTo { get; set; }

    /// <summary>
    /// Gets or sets the page number for pagination (1-based).
    /// </summary>
    public int PageNumber { get; set; } = 1;

    /// <summary>
    /// Gets or sets the page size for pagination.
    /// </summary>
    public int PageSize { get; set; } = 20;
}
