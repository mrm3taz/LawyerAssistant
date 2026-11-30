using System;
using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace LawyerAssistant.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261016180000_AddBillingForms")]
public sealed class AddBillingForms : Migration
{
    protected override void Up(MigrationBuilder b)
    {
        b.CreateTable("BillingProfiles", columns: t => new
        {
            Id = t.Column<Guid>(type: "uuid", nullable: false),
            LawyerUserId = t.Column<Guid>(type: "uuid", nullable: false),
            SettingsJson = t.Column<string>(type: "text", nullable: false),
            CreatedAtUtc = t.Column<DateTime>(type: "timestamp with time zone", nullable: false),
            UpdatedAtUtc = t.Column<DateTime>(type: "timestamp with time zone", nullable: true),
            CreatedBy = t.Column<Guid>(type: "uuid", nullable: true),
            UpdatedBy = t.Column<Guid>(type: "uuid", nullable: true),
            IsDeleted = t.Column<bool>(type: "boolean", nullable: false)
        }, constraints: t => t.PrimaryKey("PK_BillingProfiles", x => x.Id));
        b.CreateIndex("IX_BillingProfiles_LawyerUserId", "BillingProfiles", "LawyerUserId", unique: true);

        b.CreateTable("BillingForms", columns: t => new
        {
            Id = t.Column<Guid>(type: "uuid", nullable: false),
            CaseId = t.Column<Guid>(type: "uuid", nullable: false),
            LawyerUserId = t.Column<Guid>(type: "uuid", nullable: false),
            Number = t.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
            TemplateKey = t.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
            FieldsJson = t.Column<string>(type: "text", nullable: false),
            BrandingJson = t.Column<string>(type: "text", nullable: false),
            PublishedAtUtc = t.Column<DateTime>(type: "timestamp with time zone", nullable: true),
            EmailedAtUtc = t.Column<DateTime>(type: "timestamp with time zone", nullable: true),
            CreatedAtUtc = t.Column<DateTime>(type: "timestamp with time zone", nullable: false),
            UpdatedAtUtc = t.Column<DateTime>(type: "timestamp with time zone", nullable: true),
            CreatedBy = t.Column<Guid>(type: "uuid", nullable: true),
            UpdatedBy = t.Column<Guid>(type: "uuid", nullable: true),
            IsDeleted = t.Column<bool>(type: "boolean", nullable: false)
        }, constraints: t =>
        {
            t.PrimaryKey("PK_BillingForms", x => x.Id);
            t.ForeignKey("FK_BillingForms_Cases_CaseId", x => x.CaseId, "Cases", "Id", onDelete: ReferentialAction.Restrict);
        });
        b.CreateIndex("IX_BillingForms_Number", "BillingForms", "Number", unique: true);
        b.CreateIndex("IX_BillingForms_CaseId_PublishedAtUtc", "BillingForms", new[] { "CaseId", "PublishedAtUtc" });
    }
    protected override void Down(MigrationBuilder b)
    {
        b.DropTable("BillingForms");
        b.DropTable("BillingProfiles");
    }
}
