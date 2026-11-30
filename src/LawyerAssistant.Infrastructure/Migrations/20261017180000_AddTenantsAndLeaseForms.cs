using System;
using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace LawyerAssistant.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261017180000_AddTenantsAndLeaseForms")]
public sealed class AddTenantsAndLeaseForms : Migration
{
    protected override void Up(MigrationBuilder b)
    {
        b.CreateTable("Tenants", columns: t => new
        {
            Id = t.Column<Guid>(type: "uuid", nullable: false),
            LawyerUserId = t.Column<Guid>(type: "uuid", nullable: false),
            FullName = t.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
            Email = t.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
            Phone = t.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
            NationalId = t.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
            Address = t.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
            PortalUserId = t.Column<Guid>(type: "uuid", nullable: true),
            InvitationHash = t.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
            InvitationExpiresAtUtc = t.Column<DateTime>(type: "timestamp with time zone", nullable: true),
            CreatedAtUtc = t.Column<DateTime>(type: "timestamp with time zone", nullable: false),
            UpdatedAtUtc = t.Column<DateTime>(type: "timestamp with time zone", nullable: true),
            CreatedBy = t.Column<Guid>(type: "uuid", nullable: true),
            UpdatedBy = t.Column<Guid>(type: "uuid", nullable: true),
            IsDeleted = t.Column<bool>(type: "boolean", nullable: false)
        }, constraints: t => t.PrimaryKey("PK_Tenants", x => x.Id));
        b.CreateIndex("IX_Tenants_LawyerUserId", "Tenants", "LawyerUserId");
        b.CreateIndex("IX_Tenants_PortalUserId", "Tenants", "PortalUserId");

        b.AlterColumn<Guid>(name: "CaseId", table: "BillingForms", type: "uuid", nullable: true,
            oldClrType: typeof(Guid), oldType: "uuid");
        b.AddColumn<Guid>(name: "TenantId", table: "BillingForms", type: "uuid", nullable: true);
        b.AddColumn<Guid>(name: "LessorClientId", table: "BillingForms", type: "uuid", nullable: true);
        b.CreateIndex("IX_BillingForms_TenantId_PublishedAtUtc", "BillingForms", new[] { "TenantId", "PublishedAtUtc" });
        b.CreateIndex("IX_BillingForms_LessorClientId", "BillingForms", "LessorClientId");
        b.AddForeignKey(
            name: "FK_BillingForms_Tenants_TenantId",
            table: "BillingForms",
            column: "TenantId",
            principalTable: "Tenants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
        b.AddForeignKey(
            name: "FK_BillingForms_Clients_LessorClientId",
            table: "BillingForms",
            column: "LessorClientId",
            principalTable: "Clients",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder b)
    {
        b.DropForeignKey("FK_BillingForms_Tenants_TenantId", "BillingForms");
        b.DropForeignKey("FK_BillingForms_Clients_LessorClientId", "BillingForms");
        b.DropIndex("IX_BillingForms_TenantId_PublishedAtUtc", "BillingForms");
        b.DropIndex("IX_BillingForms_LessorClientId", "BillingForms");
        b.DropColumn("TenantId", "BillingForms");
        b.DropColumn("LessorClientId", "BillingForms");
        // A rollback requires removing any tenant-only forms first; they have no CaseId.
        b.AlterColumn<Guid>(name: "CaseId", table: "BillingForms", type: "uuid", nullable: false,
            oldClrType: typeof(Guid), oldType: "uuid", oldNullable: true);
        b.DropTable("Tenants");
    }
}
