namespace TodoListApp.WebApi.Models.DTOs;

using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Represents a tag that can be associated with tasks.
/// </summary>
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed class TagDto
{
    /// <summary>
    /// Gets or sets the tag identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the tag name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the number of tasks associated with this tag.
    /// </summary>
    public int TaskCount { get; set; }
}
