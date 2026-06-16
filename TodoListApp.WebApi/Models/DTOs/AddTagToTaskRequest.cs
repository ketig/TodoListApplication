namespace TodoListApp.WebApi.Models.DTOs;

using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Request model for adding a tag to a task.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed class AddTagToTaskRequest
{
    /// <summary>
    /// Gets or sets the tag name to add to the task.
    /// </summary>
    public string TagName { get; set; } = string.Empty;
}
