namespace LawyerAssistant.Domain.Audit;

/// <summary>Append-only record of who did what. Never updated or deleted by the app.</summary>
public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    public Guid? UserId { get; set; }
    public string? UserEmail { get; set; }
    public string Action { get; set; } = default!;      // Created / Updated / Deleted
    public string EntityName { get; set; } = default!;
    public string EntityId { get; set; } = default!;
    public string? Changes { get; set; }                // JSON: { "Field": [old, new] }
}
