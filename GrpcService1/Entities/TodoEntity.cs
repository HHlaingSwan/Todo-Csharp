namespace GrpcService1.Entities;

public class TodoEntity
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public bool IsComplete { get; set; }
}
