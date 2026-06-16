namespace TodoListApp.WebApp.Services;

using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text;
using System.Text.Json;
using TodoListApp.WebApp.Contracts;
using TodoListApp.WebApp.Models;

/// <summary>
/// Service implementation for interacting with the TodoList Web API.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
internal sealed partial class TodoListWebApiService : ITodoListWebApiService
{
    private const string ApplicationJson = "application/json";

#pragma warning disable IDE0090
    private static readonly JsonSerializerOptions JsonSerializerOptions = new JsonSerializerOptions()
    {
        PropertyNameCaseInsensitive = true,
    };
#pragma warning restore IDE0090

    private readonly HttpClient httpClient;
    private readonly ILogger<TodoListWebApiService> logger;
    private readonly JsonSerializerOptions jsonOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="TodoListWebApiService"/> class.
    /// </summary>
    /// <param name="httpClient">The HTTP client.</param>
    /// <param name="logger">The logger.</param>
    public TodoListWebApiService(HttpClient httpClient, ILogger<TodoListWebApiService> logger)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));

        this.jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
        };

        // Validate that BaseAddress is configured
        if (this.httpClient.BaseAddress == null)
        {
            throw new InvalidOperationException(
                "HttpClient BaseAddress is not configured. Please ensure it's set in Program.cs");
        }

        Log.ServiceInitialized(this.logger, this.httpClient.BaseAddress);
    }

    /// <inheritdoc/>
    public async Task<List<TodoList>> GetTodoListsAsync()
    {
        try
        {
            Log.FetchingAllTodoLists(this.logger);

            var response = await this.httpClient.GetAsync(new Uri("api/TodoLists?pageSize=100", UriKind.Relative));

#pragma warning disable IDE0058
            response.EnsureSuccessStatusCode();
#pragma warning restore IDE0058

            var content = await response.Content.ReadAsStringAsync();
            var apiResponse = JsonSerializer.Deserialize<ApiPagedResponse>(content, this.jsonOptions);

            return apiResponse?.Items ?? new List<TodoList>();
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorFetchingTodoLists(this.logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<TodoList?> GetTodoListByIdAsync(int id)
    {
        try
        {
            Log.FetchingTodoListById(this.logger, id);

            var response = await this.httpClient.GetAsync(new Uri($"api/todolists/{id}", UriKind.Relative));

            if (!response.IsSuccessStatusCode)
            {
                Log.TodoListNotFound(this.logger, id);
                return null;
            }

            var content = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<TodoList>(content, this.jsonOptions);
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorFetchingTodoListById(this.logger, id, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<TodoList> CreateTodoListAsync(string title, string? description)
    {
        try
        {
            Log.CreatingTodoList(this.logger);

            var requestData = new { title, description };
            var json = JsonSerializer.Serialize(requestData);
            using var content = new StringContent(json, Encoding.UTF8, ApplicationJson);

            var response = await this.httpClient.PostAsync(new Uri("api/todolists", UriKind.Relative), content);

#pragma warning disable IDE0058
            response.EnsureSuccessStatusCode();
#pragma warning restore IDE0058

            var responseContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<TodoList>(responseContent, this.jsonOptions)
                   ?? throw new InvalidOperationException("Failed to deserialize created list");
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorCreatingTodoList(this.logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<bool> UpdateTodoListAsync(int id, string title, string? description)
    {
        try
        {
            Log.UpdatingTodoList(this.logger, id);

            var requestData = new { title, description };
            var json = JsonSerializer.Serialize(requestData);
            using var content = new StringContent(json, Encoding.UTF8, ApplicationJson);

            var response = await this.httpClient.PutAsync(
                new Uri($"api/todolists/{id}", UriKind.Relative),
                content);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorUpdatingTodoList(this.logger, id, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<bool> DeleteTodoListAsync(int id)
    {
        try
        {
            Log.DeletingTodoList(this.logger, id);

            var response = await this.httpClient.DeleteAsync(new Uri($"api/todolists/{id}", UriKind.Relative));
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorDeletingTodoList(this.logger, id, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<List<TodoTask>> GetTasksAsync(int todoListId)
    {
        try
        {
            Log.FetchingTasks(this.logger, todoListId);

            var response = await this.httpClient.GetAsync(new Uri($"api/todolists/{todoListId}/tasks?pageSize=100", UriKind.Relative));

#pragma warning disable IDE0058
            response.EnsureSuccessStatusCode();
#pragma warning restore IDE0058

            var content = await response.Content.ReadAsStringAsync();
            var apiResponse = JsonSerializer.Deserialize<ApiPagedTaskResponse>(content, this.jsonOptions);

            return apiResponse?.Items ?? new List<TodoTask>();
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorFetchingTasks(this.logger, todoListId, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<TodoTask?> GetTaskByIdAsync(int todoListId, int taskId)
    {
        try
        {
            Log.FetchingTaskById(this.logger, taskId, todoListId);

            var response = await this.httpClient.GetAsync(new Uri($"api/todolists/{todoListId}/tasks/{taskId}", UriKind.Relative));

            if (!response.IsSuccessStatusCode)
            {
                Log.TaskNotFoundInList(this.logger, taskId, todoListId);
                return null;
            }

            var content = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<TodoTask>(content, this.jsonOptions);
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorFetchingTaskById(this.logger, taskId, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<TodoTask> CreateTaskAsync(int todoListId, string title, string? description, DateTime? dueDate)
    {
        try
        {
            Log.CreatingTask(this.logger, todoListId);

            var requestData = new { title, description, dueDate };
            var json = JsonSerializer.Serialize(requestData);
            using var content = new StringContent(json, Encoding.UTF8, ApplicationJson);

            var response = await this.httpClient.PostAsync(new Uri($"api/todolists/{todoListId}/tasks", UriKind.Relative), content);

#pragma warning disable IDE0058
            response.EnsureSuccessStatusCode();
#pragma warning restore IDE0058

            var responseContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<TodoTask>(responseContent, this.jsonOptions)
                   ?? throw new InvalidOperationException("Failed to deserialize created task");
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorCreatingTask(this.logger, todoListId, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<bool> UpdateTaskAsync(int todoListId, int taskId, string title, string? description, DateTime? dueDate, string status)
    {
        try
        {
            Log.UpdatingTask(this.logger, taskId);

            var requestData = new { title, description, dueDate, status };
            var json = JsonSerializer.Serialize(requestData);
            using var content = new StringContent(json, Encoding.UTF8, ApplicationJson);

            var response = await this.httpClient.PutAsync(
                new Uri($"api/todolists/{todoListId}/tasks/{taskId}", UriKind.Relative),
                content);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorUpdatingTask(this.logger, taskId, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<bool> DeleteTaskAsync(int todoListId, int taskId)
    {
        try
        {
            Log.DeletingTask(this.logger, taskId);

            var response = await this.httpClient.DeleteAsync(new Uri($"api/todolists/{todoListId}/tasks/{taskId}", UriKind.Relative));
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorDeletingTask(this.logger, taskId, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<List<TodoTask>> GetAssignedTasksAsync(string? status = null, string? sortBy = null, string sortOrder = "asc")
    {
        try
        {
            var url = "api/assigned-tasks?pageSize=100";

            if (!string.IsNullOrWhiteSpace(status))
            {
                url += $"&status={status}";
            }

            if (!string.IsNullOrWhiteSpace(sortBy))
            {
                url += $"&sortBy={sortBy}";

                if (!string.IsNullOrWhiteSpace(sortOrder))
                {
                    url += $"&sortOrder={sortOrder}";
                }
            }
            else
            {
                url += $"&sortBy=default&sortOrder={sortOrder}";
            }

            Log.FetchingAssignedTasks(this.logger, url);

            var response = await this.httpClient.GetAsync(new Uri(url, UriKind.Relative));

#pragma warning disable IDE0058
            response.EnsureSuccessStatusCode();
#pragma warning restore IDE0058

            var content = await response.Content.ReadAsStringAsync();
            var apiResponse = JsonSerializer.Deserialize<ApiPagedTaskResponse>(content, this.jsonOptions);

            return apiResponse?.Items ?? new List<TodoTask>();
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorFetchingAssignedTasks(this.logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<TodoTask?> UpdateTaskStatusAsync(int taskId, string newStatus)
    {
        try
        {
            Log.UpdatingTaskStatus(this.logger, taskId, newStatus);

            var requestData = new { status = newStatus };
            var json = JsonSerializer.Serialize(requestData);
            using var content = new StringContent(json, Encoding.UTF8, ApplicationJson);

            var response = await this.httpClient.PatchAsync(new Uri($"api/assigned-tasks/{taskId}/status", UriKind.Relative), content);

            if (!response.IsSuccessStatusCode)
            {
                Log.FailedToUpdateTaskStatus(this.logger, taskId);
                return null;
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<TodoTask>(responseContent, this.jsonOptions);
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorUpdatingTaskStatus(this.logger, taskId, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public Task<(List<TaskSearchWebApiModel> Tasks, int TotalCount)> SearchTasksAsync(TaskSearchCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var queryParams = new List<string>();

        if (!string.IsNullOrWhiteSpace(criteria.SearchText))
        {
            queryParams.Add($"searchText={Uri.EscapeDataString(criteria.SearchText)}");
        }

        if (criteria.CreatedDateFrom.HasValue)
        {
            queryParams.Add($"createdFrom={criteria.CreatedDateFrom.Value:yyyy-MM-dd}");
        }

        if (criteria.CreatedDateTo.HasValue)
        {
            queryParams.Add($"createdTo={criteria.CreatedDateTo.Value:yyyy-MM-dd}");
        }

        if (criteria.DueDateFrom.HasValue)
        {
            queryParams.Add($"dueFrom={criteria.DueDateFrom.Value:yyyy-MM-dd}");
        }

        if (criteria.DueDateTo.HasValue)
        {
            queryParams.Add($"dueTo={criteria.DueDateTo.Value:yyyy-MM-dd}");
        }

        queryParams.Add($"pageNumber={criteria.Page}");
        queryParams.Add($"pageSize={criteria.PageSize}");

        var relativeUrl = $"api/TaskSearch/search?{string.Join("&", queryParams)}";

        return this.SearchTasksCoreAsync(relativeUrl, criteria.SearchText);
    }

    /// <inheritdoc/>
    public async Task<List<TagWebApiModel>> GetAllTagsAsync()
    {
        try
        {
            Log.FetchingAllTags(this.logger);

            var response = await this.httpClient.GetAsync(new Uri("api/tags", UriKind.Relative));

            if (!response.IsSuccessStatusCode)
            {
                Log.FailedToFetchTags(this.logger, response.StatusCode);
                return new List<TagWebApiModel>();
            }

            var content = await response.Content.ReadAsStringAsync();
            var tags = JsonSerializer.Deserialize<List<TagWebApiModel>>(content, this.jsonOptions);

            return tags ?? new List<TagWebApiModel>();
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorFetchingTags(this.logger, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<List<TagWebApiModel>> GetTaskTagsAsync(int todoListId, int taskId)
    {
        try
        {
            Log.FetchingTaskTags(this.logger, taskId, todoListId);

            var response = await this.httpClient.GetAsync(
                new Uri($"api/Tags/tasks/{taskId}", UriKind.Relative));

            if (!response.IsSuccessStatusCode)
            {
                Log.FailedToFetchTaskTags(this.logger, taskId);
                return new List<TagWebApiModel>();
            }

            var content = await response.Content.ReadAsStringAsync();
            var tags = JsonSerializer.Deserialize<List<TagWebApiModel>>(content, this.jsonOptions);

            return tags ?? new List<TagWebApiModel>();
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorFetchingTaskTags(this.logger, taskId, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<TagWebApiModel?> AddTagToTaskAsync(int todoListId, int taskId, string tagName)
    {
        try
        {
            Log.AddingTagToTask(this.logger, tagName, taskId);

            var requestData = new { TagName = tagName };
            var json = JsonSerializer.Serialize(requestData);
            using var content = new StringContent(json, Encoding.UTF8, ApplicationJson);

            var response = await this.httpClient.PostAsync(new Uri($"api/Tags/tasks/{taskId}", UriKind.Relative), content);

            if (!response.IsSuccessStatusCode)
            {
                Log.FailedToAddTag(this.logger, tagName, taskId);
                return null;
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<TagWebApiModel>(responseContent, this.jsonOptions);
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorAddingTag(this.logger, tagName, taskId, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<bool> RemoveTagFromTaskAsync(int todoListId, int taskId, int tagId)
    {
        try
        {
            Log.RemovingTagFromTask(this.logger, tagId, taskId);

            var response = await this.httpClient.DeleteAsync(
                new Uri($"api/Tags/tasks/{taskId}/tags/{tagId}", UriKind.Relative));

            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorRemovingTag(this.logger, tagId, taskId, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<List<TodoTask>> GetTasksByTagAsync(int tagId)
    {
        try
        {
            Log.FetchingTasksByTag(this.logger, tagId);

            var response = await this.httpClient.GetAsync(
                new Uri($"api/tags/{tagId}/tasks", UriKind.Relative));

            if (!response.IsSuccessStatusCode)
            {
                Log.FailedToFetchTasksByTag(this.logger, tagId);
                return new List<TodoTask>();
            }

            var content = await response.Content.ReadAsStringAsync();
            var tasks = JsonSerializer.Deserialize<List<TodoTask>>(content, this.jsonOptions);

            return tasks ?? new List<TodoTask>();
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorFetchingTasksByTag(this.logger, tagId, ex);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<List<CommentWebApiModel>> GetTaskCommentsAsync(int todoListId, int taskId)
    {
        try
        {
            Log.FetchingTaskComments(this.logger, taskId);

            Console.WriteLine($"Calling API: api/tasks/{taskId}/comments");

            var response = await this.httpClient.GetAsync(
                new Uri($"api/tasks/{taskId}/Comments", UriKind.Relative));

            Console.WriteLine($"API Response Status: {response.StatusCode}");

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Log.FailedToFetchComments(this.logger, response.StatusCode, errorContent);
                return new List<CommentWebApiModel>();
            }

            var content = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"API Response Content: {content}");

            var comments = JsonSerializer.Deserialize<List<CommentWebApiModel>>(content, this.jsonOptions);

            return comments ?? new List<CommentWebApiModel>();
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorFetchingComments(this.logger, taskId, ex);
            return new List<CommentWebApiModel>();
        }
    }

    /// <inheritdoc/>
    public async Task<CommentWebApiModel?> CreateCommentAsync(int todoListId, int taskId, string text)
    {
        try
        {
            Log.CreatingCommentOnTask(this.logger, taskId);

            var requestData = new { Text = text };
            var json = JsonSerializer.Serialize(requestData);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await this.httpClient.PostAsync(
                new Uri($"api/tasks/{taskId}/Comments", UriKind.Relative),
                content);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Log.FailedToCreateComment(this.logger, response.StatusCode, errorContent);
                return null;
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<CommentWebApiModel>(responseContent, this.jsonOptions);
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorCreatingComment(this.logger, taskId, ex);
            return null;
        }
    }

    /// <inheritdoc/>
    public async Task<CommentWebApiModel?> UpdateCommentAsync(int todoListId, int taskId, int commentId, string text)
    {
        try
        {
            Log.UpdatingComment(this.logger, commentId);

            var requestData = new { Text = text };
            var json = JsonSerializer.Serialize(requestData);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await this.httpClient.PutAsync(
                new Uri($"api/tasks/{taskId}/comments/{commentId}", UriKind.Relative),
                content);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Log.FailedToUpdateComment(this.logger, response.StatusCode, errorContent);
                return null;
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<CommentWebApiModel>(responseContent, this.jsonOptions);
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorUpdatingComment(this.logger, commentId, ex);
            return null;
        }
    }

    /// <inheritdoc/>
    public async Task<bool> DeleteCommentAsync(int todoListId, int taskId, int commentId)
    {
        try
        {
            Log.DeletingComment(this.logger, commentId);

            var response = await this.httpClient.DeleteAsync(
                new Uri($"api/tasks/{taskId}/comments/{commentId}", UriKind.Relative));

            if (response.IsSuccessStatusCode)
            {
                return true;
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Log.FailedToDeleteComment(this.logger, response.StatusCode, errorContent);
                return false;
            }
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorDeletingComment(this.logger, commentId, ex);
            return false;
        }
    }

    private async Task<(List<TaskSearchWebApiModel> Tasks, int TotalCount)> SearchTasksCoreAsync(string relativeUrl, string? searchText)
    {
        try
        {
            Log.SearchingTasks(this.logger, this.httpClient.BaseAddress, relativeUrl);

            var response = await this.httpClient.GetAsync(new Uri(relativeUrl, UriKind.Relative));

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<SearchResultResponse>(content, JsonSerializerOptions);

                if (result == null)
                {
                    Log.FailedToDeserializeSearchResults(this.logger);
                    return (new List<TaskSearchWebApiModel>(), 0);
                }

                Log.SearchCompleted(this.logger, result.TotalCount);
                return (result.Tasks ?? new List<TaskSearchWebApiModel>(), result.TotalCount);
            }

            Log.FailedToSearchTasks(this.logger, response.StatusCode);
            return (new List<TaskSearchWebApiModel>(), 0);
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorSearchingForTasksHttp(this.logger, ex);
            throw new InvalidOperationException(
                $"Failed to connect to Web API at {this.httpClient.BaseAddress}. Please ensure the Web API is running.",
                ex);
        }
        catch (JsonException ex)
        {
            Log.ErrorSearchingForTasksJson(this.logger, ex);
            throw new InvalidOperationException(
                "Failed to parse Web API response. The response format may be incorrect.",
                ex);
        }
        catch (Exception ex)
        {
            Log.ErrorSearchingForTasks(this.logger, ex, searchText ?? string.Empty);
            throw;
        }
    }

    /// <summary>
    /// High-performance logging using LoggerMessage source generator.
    /// </summary>
    private static partial class Log
    {
        [LoggerMessage(
            EventId = 5001,
            Level = LogLevel.Information,
            Message = "Fetching all to-do lists from API")]
        public static partial void FetchingAllTodoLists(ILogger logger);

        [LoggerMessage(
            EventId = 5002,
            Level = LogLevel.Error,
            Message = "Error fetching to-do lists from API")]
        public static partial void ErrorFetchingTodoLists(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 5010,
            Level = LogLevel.Information,
            Message = "Fetching to-do list {listId} from API")]
        public static partial void FetchingTodoListById(ILogger logger, int listId);

        [LoggerMessage(
            EventId = 5011,
            Level = LogLevel.Warning,
            Message = "To-do list {listId} not found")]
        public static partial void TodoListNotFound(ILogger logger, int listId);

        [LoggerMessage(
            EventId = 5012,
            Level = LogLevel.Error,
            Message = "Error fetching to-do list {listId} from API")]
        public static partial void ErrorFetchingTodoListById(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 5020,
            Level = LogLevel.Information,
            Message = "Creating new to-do list via API")]
        public static partial void CreatingTodoList(ILogger logger);

        [LoggerMessage(
            EventId = 5021,
            Level = LogLevel.Error,
            Message = "Error creating to-do list via API")]
        public static partial void ErrorCreatingTodoList(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 5030,
            Level = LogLevel.Information,
            Message = "Updating to-do list {listId} via API")]
        public static partial void UpdatingTodoList(ILogger logger, int listId);

        [LoggerMessage(
            EventId = 5031,
            Level = LogLevel.Error,
            Message = "Error updating to-do list {listId} via API")]
        public static partial void ErrorUpdatingTodoList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 5040,
            Level = LogLevel.Information,
            Message = "Deleting to-do list {listId} via API")]
        public static partial void DeletingTodoList(ILogger logger, int listId);

        [LoggerMessage(
            EventId = 5041,
            Level = LogLevel.Error,
            Message = "Error deleting to-do list {listId} via API")]
        public static partial void ErrorDeletingTodoList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 5050,
            Level = LogLevel.Information,
            Message = "Fetching tasks for list {listId} from API")]
        public static partial void FetchingTasks(ILogger logger, int listId);

        [LoggerMessage(
            EventId = 5051,
            Level = LogLevel.Error,
            Message = "Error fetching tasks for list {listId} from API")]
        public static partial void ErrorFetchingTasks(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 5060,
            Level = LogLevel.Information,
            Message = "Fetching task {taskId} from list {listId} from API")]
        public static partial void FetchingTaskById(ILogger logger, int taskId, int listId);

        [LoggerMessage(
            EventId = 5061,
            Level = LogLevel.Warning,
            Message = "Task {taskId} not found in list {listId}")]
        public static partial void TaskNotFoundInList(ILogger logger, int taskId, int listId);

        [LoggerMessage(
            EventId = 5062,
            Level = LogLevel.Error,
            Message = "Error fetching task {taskId} from API")]
        public static partial void ErrorFetchingTaskById(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 5070,
            Level = LogLevel.Information,
            Message = "Creating task in list {listId} via API")]
        public static partial void CreatingTask(ILogger logger, int listId);

        [LoggerMessage(
            EventId = 5071,
            Level = LogLevel.Error,
            Message = "Error creating task in list {listId} via API")]
        public static partial void ErrorCreatingTask(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 5080,
            Level = LogLevel.Information,
            Message = "Updating task {taskId} via API")]
        public static partial void UpdatingTask(ILogger logger, int taskId);

        [LoggerMessage(
            EventId = 5081,
            Level = LogLevel.Error,
            Message = "Error updating task {taskId} via API")]
        public static partial void ErrorUpdatingTask(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 5090,
            Level = LogLevel.Information,
            Message = "Deleting task {taskId} via API")]
        public static partial void DeletingTask(ILogger logger, int taskId);

        [LoggerMessage(
            EventId = 5091,
            Level = LogLevel.Error,
            Message = "Error deleting task {taskId} via API")]
        public static partial void ErrorDeletingTask(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 5100,
            Level = LogLevel.Information,
            Message = "Fetching assigned tasks from URL: {url}")]
        public static partial void FetchingAssignedTasks(ILogger logger, string url);

        [LoggerMessage(
            EventId = 5101,
            Level = LogLevel.Error,
            Message = "Error fetching assigned tasks from API")]
        public static partial void ErrorFetchingAssignedTasks(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 5110,
            Level = LogLevel.Information,
            Message = "Updating status of task {taskId} to {status} via API")]
        public static partial void UpdatingTaskStatus(ILogger logger, int taskId, string status);

        [LoggerMessage(
            EventId = 5111,
            Level = LogLevel.Warning,
            Message = "Failed to update task {taskId} status")]
        public static partial void FailedToUpdateTaskStatus(ILogger logger, int taskId);

        [LoggerMessage(
            EventId = 5112,
            Level = LogLevel.Error,
            Message = "Error updating task {taskId} status via API")]
        public static partial void ErrorUpdatingTaskStatus(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 5200,
            Level = LogLevel.Warning,
            Message = "Failed to search tasks. Status code: {StatusCode}")]
        public static partial void FailedToSearchTasks(ILogger logger, HttpStatusCode statusCode);

        [LoggerMessage(
            EventId = 5201,
            Level = LogLevel.Error,
            Message = "Error searching for tasks with criteria: {SearchText}")]
        public static partial void ErrorSearchingForTasks(ILogger logger, Exception ex, string? searchText);

        [LoggerMessage(
            EventId = 5205,
            Level = LogLevel.Error,
            Message = "JSON deserialization error searching for tasks")]
        public static partial void ErrorSearchingForTasksJson(ILogger logger, Exception ex);

        [LoggerMessage(
           EventId = 5206,
           Level = LogLevel.Information,
           Message = "Searching tasks with URL: {baseAddress}{RelativeUrl}")]
        public static partial void SearchingTasks(ILogger logger, Uri? baseAddress, string relativeUrl);

        [LoggerMessage(
            EventId = 5207,
            Level = LogLevel.Information,
            Message = "TodoListWebApiService initialized with base URL: {baseAddress}")]
        public static partial void ServiceInitialized(ILogger logger, Uri? baseAddress);

        [LoggerMessage(
           EventId = 5208,
           Level = LogLevel.Warning,
           Message = "Failed to deserialize search results")]
        public static partial void FailedToDeserializeSearchResults(ILogger logger);

        [LoggerMessage(
            EventId = 5209,
            Level = LogLevel.Information,
            Message = "Search completed successfully. Found {Count} tasks")]
        public static partial void SearchCompleted(ILogger logger, int count);

        [LoggerMessage(
            EventId = 5211,
            Level = LogLevel.Error,
            Message = "HTTP request error searching for tasks")]
        public static partial void ErrorSearchingForTasksHttp(ILogger logger, Exception ex);

        [LoggerMessage(
    EventId = 6001,
    Level = LogLevel.Information,
    Message = "Fetching all tags")]
        public static partial void FetchingAllTags(ILogger logger);

        [LoggerMessage(
            EventId = 6002,
            Level = LogLevel.Warning,
            Message = "Failed to fetch tags. Status code: {StatusCode}")]
        public static partial void FailedToFetchTags(ILogger logger, HttpStatusCode statusCode);

        [LoggerMessage(
            EventId = 6003,
            Level = LogLevel.Error,
            Message = "Error fetching tags")]
        public static partial void ErrorFetchingTags(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 6004,
            Level = LogLevel.Information,
            Message = "Fetching tags for task {TaskId} in list {ListId}")]
        public static partial void FetchingTaskTags(ILogger logger, int taskId, int listId);

        [LoggerMessage(
            EventId = 6005,
            Level = LogLevel.Warning,
            Message = "Failed to fetch tags for task {TaskId}")]
        public static partial void FailedToFetchTaskTags(ILogger logger, int taskId);

        [LoggerMessage(
            EventId = 6006,
            Level = LogLevel.Error,
            Message = "Error fetching tags for task {TaskId}")]
        public static partial void ErrorFetchingTaskTags(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 6007,
            Level = LogLevel.Information,
            Message = "Adding tag '{TagName}' to task {TaskId}")]
        public static partial void AddingTagToTask(ILogger logger, string tagName, int taskId);

        [LoggerMessage(
            EventId = 6008,
            Level = LogLevel.Warning,
            Message = "Failed to add tag '{TagName}' to task {TaskId}")]
        public static partial void FailedToAddTag(ILogger logger, string tagName, int taskId);

        [LoggerMessage(
            EventId = 6009,
            Level = LogLevel.Error,
            Message = "Error adding tag '{TagName}' to task {TaskId}")]
        public static partial void ErrorAddingTag(ILogger logger, string tagName, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 6010,
            Level = LogLevel.Information,
            Message = "Removing tag {TagId} from task {TaskId}")]
        public static partial void RemovingTagFromTask(ILogger logger, int tagId, int taskId);

        [LoggerMessage(
            EventId = 6011,
            Level = LogLevel.Error,
            Message = "Error removing tag {TagId} from task {TaskId}")]
        public static partial void ErrorRemovingTag(ILogger logger, int tagId, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 6012,
            Level = LogLevel.Information,
            Message = "Fetching tasks for tag {TagId}")]
        public static partial void FetchingTasksByTag(ILogger logger, int tagId);

        [LoggerMessage(
            EventId = 6013,
            Level = LogLevel.Warning,
            Message = "Failed to fetch tasks for tag {TagId}")]
        public static partial void FailedToFetchTasksByTag(ILogger logger, int tagId);

        [LoggerMessage(
            EventId = 6014,
            Level = LogLevel.Error,
            Message = "Error fetching tasks for tag {TagId}")]
        public static partial void ErrorFetchingTasksByTag(ILogger logger, int tagId, Exception ex);

        [LoggerMessage(
        EventId = 7001,
        Level = LogLevel.Information,
        Message = "Fetching comments for task {TaskId}")]
        public static partial void FetchingTaskComments(ILogger logger, int taskId);

        [LoggerMessage(
            EventId = 7002,
            Level = LogLevel.Warning,
            Message = "Failed to fetch comments. Status: {StatusCode}, Error: {Error}")]
        public static partial void FailedToFetchComments(
            ILogger logger,
            HttpStatusCode statusCode,
            string error);

        [LoggerMessage(
            EventId = 7003,
            Level = LogLevel.Error,
            Message = "HTTP error fetching comments for task {TaskId}")]
        public static partial void HttpErrorFetchingComments(ILogger logger, int taskId, Exception ex);

        // Create Comment
        [LoggerMessage(
            EventId = 7004,
            Level = LogLevel.Information,
            Message = "Creating comment on task {TaskId}")]
        public static partial void CreatingCommentOnTask(ILogger logger, int taskId);

        [LoggerMessage(
            EventId = 7005,
            Level = LogLevel.Warning,
            Message = "Failed to create comment. Status: {StatusCode}, Error: {Error}")]
        public static partial void FailedToCreateComment(
            ILogger logger,
            HttpStatusCode statusCode,
            string error);

        [LoggerMessage(
            EventId = 7006,
            Level = LogLevel.Error,
            Message = "HTTP error creating comment on task {TaskId}")]
        public static partial void HttpErrorCreatingComment(ILogger logger, int taskId, Exception ex);

        // Update Comment
        [LoggerMessage(
            EventId = 7007,
            Level = LogLevel.Information,
            Message = "Updating comment {CommentId}")]
        public static partial void UpdatingComment(ILogger logger, int commentId);

        [LoggerMessage(
            EventId = 7008,
            Level = LogLevel.Warning,
            Message = "Failed to update comment. Status: {StatusCode}, Error: {Error}")]
        public static partial void FailedToUpdateComment(
            ILogger logger,
            HttpStatusCode statusCode,
            string error);

        [LoggerMessage(
            EventId = 7009,
            Level = LogLevel.Error,
            Message = "HTTP error updating comment {CommentId}")]
        public static partial void HttpErrorUpdatingComment(ILogger logger, int commentId, Exception ex);

        // Delete Comment
        [LoggerMessage(
            EventId = 7010,
            Level = LogLevel.Information,
            Message = "Deleting comment {CommentId}")]
        public static partial void DeletingComment(ILogger logger, int commentId);

        [LoggerMessage(
            EventId = 7011,
            Level = LogLevel.Warning,
            Message = "Failed to delete comment. Status: {StatusCode}, Error: {Error}")]
        public static partial void FailedToDeleteComment(
            ILogger logger,
            HttpStatusCode statusCode,
            string error);

        [LoggerMessage(
            EventId = 7012,
            Level = LogLevel.Error,
            Message = "HTTP error deleting comment {CommentId}")]
        public static partial void HttpErrorDeletingComment(ILogger logger, int commentId, Exception ex);
    }

    /// <summary>
    /// Response model for search results from Web API.
    /// </summary>
    private sealed class SearchResultResponse
    {
        public List<TaskSearchWebApiModel> Tasks { get; set; } = new List<TaskSearchWebApiModel>();

        public int TotalCount { get; }
    }

    /// <summary>
    /// Helper class for deserializing paginated API responses.
    /// </summary>
    private sealed class ApiPagedResponse
    {
        /// <summary>
        /// Gets or sets the items.
        /// </summary>
        public List<TodoList> Items { get; set; } = new List<TodoList>();
    }

    /// <summary>
    /// Helper class for deserializing paginated task API responses.
    /// </summary>
    private sealed class ApiPagedTaskResponse
    {
        /// <summary>
        /// Gets or sets the items.
        /// </summary>
        public List<TodoTask> Items { get; set; } = new List<TodoTask>();
    }
}
