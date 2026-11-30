namespace LawyerAssistant.Api.Office;

/// <summary>
/// Single-instance development WOPI lock manager. For multi-node production deployments,
/// replace this with shared persistent lock storage such as PostgreSQL or Redis.
/// </summary>
public sealed class OfficeLocks
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, (string Key, DateTime Expires)> _locks = new();
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    public string? Current(Guid id)
    {
        lock (_gate)
        {
            if (!_locks.TryGetValue(id, out var item)) return null;
            if (item.Expires > DateTime.UtcNow) return item.Key;
            _locks.Remove(id);
            return null;
        }
    }

    public bool Lock(Guid id, string proposed, bool refresh = false)
    {
        if (string.IsNullOrWhiteSpace(proposed)) return false;
        lock (_gate)
        {
            var existing = Current(id);
            if (existing is not null && existing != proposed) return false;
            if (refresh && existing is null) return false;
            _locks[id] = (proposed, DateTime.UtcNow.Add(Lifetime));
            return true;
        }
    }

    public bool Unlock(Guid id, string proposed)
    {
        lock (_gate)
        {
            var existing = Current(id);
            if (existing != proposed || existing is null) return false;
            _locks.Remove(id);
            return true;
        }
    }
}
