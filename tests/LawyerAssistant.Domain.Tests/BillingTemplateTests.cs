using LawyerAssistant.Contracts.Billing;

namespace LawyerAssistant.Domain.Tests;

public class BillingTemplateTests
{
    [Fact]
    public void EveryTemplateHasUniqueKeysAndBothLanguages()
    {
        Assert.Equal(6, BillingTemplates.All.Count);
        Assert.Equal(BillingTemplates.All.Count, BillingTemplates.All.Select(t => t.Key).Distinct().Count());
        foreach (var template in BillingTemplates.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(template.En));
            Assert.False(string.IsNullOrWhiteSpace(template.Ar));
            Assert.NotEmpty(template.Fields);
            Assert.Equal(template.Fields.Count, template.Fields.Select(f => f.Key).Distinct().Count());
            Assert.All(template.Fields, field =>
            {
                Assert.False(string.IsNullOrWhiteSpace(field.En));
                Assert.False(string.IsNullOrWhiteSpace(field.Ar));
            });
        }
    }

    [Theory]
    [InlineData("CashReceipt")]
    [InlineData("Invoice")]
    [InlineData("PaymentVoucher")]
    [InlineData("LeaseAgreement")]
    [InlineData("LegalServices")]
    [InlineData("LegalNotice")]
    public void SupportedTemplatesResolve(string key) => Assert.NotNull(BillingTemplates.Find(key));

    [Fact]
    public void UnknownTemplateIsRejected() => Assert.Null(BillingTemplates.Find("Unknown"));
}
