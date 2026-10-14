using LawyerAssistant.Contracts.Common;

namespace LawyerAssistant.Domain.Tests;

public class EmailValidationTests
{
    [Theory]
    [InlineData("client@example.com")]
    [InlineData("first.last+case@firm.co.uk")]
    public void AcceptsWellFormedEmails(string email) =>
        Assert.True(EmailValidation.IsValid(email));

    [Theory]
    [InlineData("")]
    [InlineData("client")]
    [InlineData("client@firm")]
    [InlineData("client.firm.com")]
    [InlineData("@firm.com")]
    [InlineData("client@.com")]
    [InlineData("client..name@firm.com")]
    public void RejectsMalformedEmails(string email) =>
        Assert.False(EmailValidation.IsValid(email));
}
