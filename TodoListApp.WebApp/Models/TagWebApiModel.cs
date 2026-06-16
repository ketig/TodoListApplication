namespace TodoListApp.WebApp.Models;

using System.Security.Cryptography;

/// <summary>
/// Model representing a tag from the Web API.
/// </summary>
#pragma warning disable CA1515
public class TagWebApiModel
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

    /// <summary>
    /// Gets or sets the tag color (hex code).
    /// </summary>
    public string? Color { get; set; } = GetRandomColor();

    private static string GetRandomColor()
    {
        var colors = new[] { "#667eea", "#764ba2", "#f093fb", "#4facfe" };
        return colors[RandomNumberGenerator.GetInt32(colors.Length)];
    }
}
