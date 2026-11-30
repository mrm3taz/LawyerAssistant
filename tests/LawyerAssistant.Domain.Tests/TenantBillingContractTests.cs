using LawyerAssistant.Contracts.Billing;
using LawyerAssistant.Contracts.Tenants;

namespace LawyerAssistant.Domain.Tests;

public sealed class TenantBillingContractTests
{
    [Fact]
    public void LegacyCaseBillingRequestDoesNotRequireTenantFields()
    {
        var caseId = Guid.NewGuid();
        var request = new BillingSaveRequest(caseId, "CashReceipt", new());
        Assert.Equal(caseId, request.CaseId);
        Assert.Null(request.TenantId);
        Assert.Null(request.LessorClientId);
    }

    [Fact]
    public void TenantBillingRequestHasLessorWithoutCaseNumber()
    {
        var tenantId = Guid.NewGuid();
        var lessorId = Guid.NewGuid();
        var request = new BillingSaveRequest(Guid.Empty, "LeaseAgreement", new(), tenantId, lessorId);
        Assert.Equal(Guid.Empty, request.CaseId);
        Assert.Equal(tenantId, request.TenantId);
        Assert.Equal(lessorId, request.LessorClientId);
        Assert.NotNull(BillingTemplates.Find(request.TemplateKey));
    }

    [Fact]
    public void TenantDtoStartsUnlinked()
    {
        Assert.False(new TenantDto().PortalLinked);
    }
}
