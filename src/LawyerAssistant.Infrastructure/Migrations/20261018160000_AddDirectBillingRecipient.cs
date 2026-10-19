using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace LawyerAssistant.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261018160000_AddDirectBillingRecipient")]
public sealed class AddDirectBillingRecipient : Migration
{
    protected override void Up(MigrationBuilder b)
    {
        b.AddColumn<Guid?>(name: "RecipientUserId", table: "BillingForms", type: "uuid", nullable: true);
        b.AddColumn<string>(name: "RecipientName", table: "BillingForms", type: "character varying(256)", maxLength: 256, nullable: true);
        b.CreateIndex(name: "IX_BillingForms_RecipientUserId", table: "BillingForms", column: "RecipientUserId");
        b.AddForeignKey(name: "FK_BillingForms_AspNetUsers_RecipientUserId", table: "BillingForms", column: "RecipientUserId",
            principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder b)
    {
        b.DropForeignKey(name: "FK_BillingForms_AspNetUsers_RecipientUserId", table: "BillingForms");
        b.DropIndex(name: "IX_BillingForms_RecipientUserId", table: "BillingForms");
        b.DropColumn(name: "RecipientName", table: "BillingForms");
        b.DropColumn(name: "RecipientUserId", table: "BillingForms");
    }
}
