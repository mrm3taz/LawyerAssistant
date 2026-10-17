namespace LawyerAssistant.Contracts.Tenants;

public sealed record TenantSaveRequest(string FullName, string? Email, string? Phone, string? NationalId, string? Address);
public sealed class TenantDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = "";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? NationalId { get; set; }
    public string? Address { get; set; }
    public bool PortalLinked { get; set; }
}
public sealed record TenantInvitationResponse(string Code, DateTime ExpiresAtUtc);
public sealed record TenantClaimRequest(string Code);
