namespace TodoListApp.WebApi.Models.Entities;

internal sealed class TagEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ICollection<TaskTagEntity> TaskTags { get; set; } = new List<TaskTagEntity>();
}
