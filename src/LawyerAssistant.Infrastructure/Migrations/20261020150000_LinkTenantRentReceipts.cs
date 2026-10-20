using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace LawyerAssistant.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261020150000_LinkTenantRentReceipts")]
public sealed class LinkTenantRentReceipts : Migration
{
    protected override void Up(MigrationBuilder b) =>
        b.AddColumn<bool>(name: "AppliesToTenantBalance", table: "BillingForms",
            type: "boolean", nullable: false, defaultValue: false);

    protected override void Down(MigrationBuilder b) =>
        b.DropColumn(name: "AppliesToTenantBalance", table: "BillingForms");
}
