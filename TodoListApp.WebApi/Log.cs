namespace TodoListApp.WebApi;

#pragma warning disable SA1200
/// <summary>
/// High-performance logging methods using LoggerMessage delegates.
/// </summary>
internal static partial class Log
{
    [LoggerMessage(
        EventId = 9001,
        Level = LogLevel.Information,
        Message = "TodoList API started successfully")]
    public static partial void ApiStartedSuccessfully(ILogger logger);

    [LoggerMessage(
        EventId = 9002,
        Level = LogLevel.Information,
        Message = "Swagger UI available at: {SwaggerUrl}")]
    public static partial void SwaggerUiAvailable(ILogger logger, string swaggerUrl);
}
