namespace TodoListApp.WebApp.Models;

/// <summary>
/// View model for the assigned tasks page with filters.
/// </summary>
internal sealed class AssignedTasksViewModel
{
    /// <summary>
    /// Gets or sets the list of tasks.
    /// </summary>
    public List<TaskViewModel> Tasks { get; set; } = new List<TaskViewModel>();

    /// <summary>
    /// Gets or sets the current status filter.
    /// </summary>
    public string? StatusFilter { get; set; }

    /// <summary>
    /// Gets or sets the current sort field.
    /// </summary>
    public string? SortBy { get; set; }

    /// <summary>
    /// Gets or sets the current sort order.
    /// </summary>
    public string SortOrder { get; set; } = "asc";
}
