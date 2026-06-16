namespace TodoListApp.WebApi.Models.Entities
{
    internal sealed class TaskTagEntity
    {
        public int Id { get; set; }

        public int TaskId { get; set; }

        public TaskEntity Task { get; set; } = null!;

        public int TagId { get; set; }

        public TagEntity Tag { get; set; } = null!;
    }
}
