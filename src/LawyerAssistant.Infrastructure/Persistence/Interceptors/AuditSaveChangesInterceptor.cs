using System.Text.Json;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Domain.Audit;
using LawyerAssistant.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace LawyerAssistant.Infrastructure.Persistence.Interceptors;

/// <summary>
/// On every save: stamps created/updated info, turns hard deletes into soft deletes,
/// and writes an AuditLog row for each change.
/// </summary>
public class AuditSaveChangesInterceptor(ICurrentUser currentUser) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Apply(DbContext? context)
    {
        if (context is null) return;

        var now = DateTime.UtcNow;
        var userId = currentUser.UserId;
        var logs = new List<AuditLog>();

        foreach (var entry in context.ChangeTracker.Entries<BaseEntity>().ToList())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                {
                    entry.Entity.CreatedAtUtc = now;
                    entry.Entity.CreatedBy ??= userId;
                    logs.Add(NewLog(entry, "Created", null));
                    break;
                }
                case EntityState.Modified:
                {
                    var changes = ChangesOf(entry);
                    if (changes.Count == 0) break;

                    var deleted = changes.ContainsKey(nameof(BaseEntity.IsDeleted)) && entry.Entity.IsDeleted;
                    Stamp(entry, now, userId);
                    logs.Add(NewLog(entry, deleted ? "Deleted" : "Updated", changes));
                    break;
                }
                case EntityState.Deleted:
                {
                    // Never hard-delete legal records.
                    entry.State = EntityState.Modified;
                    entry.Property(nameof(BaseEntity.IsDeleted)).CurrentValue = true;
                    Stamp(entry, now, userId);
                    logs.Add(NewLog(entry, "Deleted", null));
                    break;
                }
            }
        }

        if (logs.Count > 0)
            context.Set<AuditLog>().AddRange(logs);
    }

    private static void Stamp(EntityEntry<BaseEntity> entry, DateTime now, Guid? userId)
    {
        entry.Property(nameof(BaseEntity.UpdatedAtUtc)).CurrentValue = now;
        if (entry.Entity is AuditableEntity)
            entry.Property(nameof(AuditableEntity.UpdatedBy)).CurrentValue = userId;
    }

    private static Dictionary<string, object?[]> ChangesOf(EntityEntry entry) =>
        entry.Properties
            .Where(p => p.IsModified
                        && !p.Metadata.IsPrimaryKey()
                        && p.Metadata.Name is not (nameof(BaseEntity.UpdatedAtUtc) or nameof(AuditableEntity.UpdatedBy)))
            .ToDictionary(p => p.Metadata.Name, p => new[] { p.OriginalValue, p.CurrentValue });

    private AuditLog NewLog(EntityEntry<BaseEntity> entry, string action, Dictionary<string, object?[]>? changes) => new()
    {
        UserId = currentUser.UserId,
        UserEmail = currentUser.Email,
        Action = action,
        EntityName = entry.Entity.GetType().Name,
        EntityId = entry.Entity.Id.ToString(),
        Changes = changes is null ? null : JsonSerializer.Serialize(changes)
    };
}
