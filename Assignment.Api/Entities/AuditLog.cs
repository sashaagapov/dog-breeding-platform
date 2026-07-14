namespace Assignment.Api.Entities;

public class AuditLog
{
    public int Id { get; set; }

    public int EntityId { get; set; }

    public required string Action { get; set; }

    public DateTime CreatedAt { get; set; }
}
