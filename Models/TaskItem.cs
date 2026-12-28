// (mock) TaskItem entity
namespace TaskApi.Models;

public class TaskItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsDone { get; set; }
    public int Priority { get; set; } = 3;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}