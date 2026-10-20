namespace LawyerAssistant.Contracts.Tenants;

public sealed record TenantSaveRequest(string FullName, string? Email, string? Phone, string? NationalId, string? Address, decimal? RecurringAmountJod = null, int BillingEveryMonths = 1, DateOnly? NextBillingDate = null, bool AutoBillingEnabled = false, bool SmsOptIn = false);
public sealed class TenantDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = "";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? NationalId { get; set; }
    public string? Address { get; set; }
    public bool PortalLinked { get; set; }
    public decimal? RecurringAmountJod { get; set; }
    public int BillingEveryMonths { get; set; }
    public DateOnly? NextBillingDate { get; set; }
    public bool AutoBillingEnabled { get; set; }
    public bool SmsOptIn { get; set; }
    public decimal OutstandingAmountJod { get; set; }
    public decimal UnappliedCreditJod { get; set; }
    public decimal OverdueAmountJod { get; set; }
    public int OverdueBillCount { get; set; }
}
public sealed record TenantInvitationResponse(string Code, DateTime ExpiresAtUtc);
public sealed record TenantClaimRequest(string Code);
