using System;
using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace LawyerAssistant.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261019150000_TenantRecurringBillingClientOwnershipHearingAttendance")]
public sealed class TenantRecurringBillingClientOwnershipHearingAttendance : Migration
{
    protected override void Up(MigrationBuilder b)
    {
        b.AddColumn<decimal>(name: "RecurringAmountJod", table: "Tenants", type: "numeric(14,2)", nullable: true);
        b.AddColumn<int>(name: "BillingEveryMonths", table: "Tenants", type: "integer", nullable: false, defaultValue: 1);
        b.AddColumn<DateOnly>(name: "NextBillingDate", table: "Tenants", type: "date", nullable: true);
        b.AddColumn<bool>(name: "AutoBillingEnabled", table: "Tenants", type: "boolean", nullable: false, defaultValue: false);
        b.AddColumn<bool>(name: "SmsOptIn", table: "Tenants", type: "boolean", nullable: false, defaultValue: false);

        b.AddColumn<decimal>(name: "AmountJod", table: "BillingForms", type: "numeric(14,2)", nullable: true);
        b.AddColumn<DateOnly>(name: "DueDate", table: "BillingForms", type: "date", nullable: true);
        b.AddColumn<DateOnly>(name: "BillingPeriodStart", table: "BillingForms", type: "date", nullable: true);
        b.AddColumn<DateTime>(name: "PaidAtUtc", table: "BillingForms", type: "timestamp with time zone", nullable: true);
        b.AddColumn<Guid>(name: "PaidByUserId", table: "BillingForms", type: "uuid", nullable: true);
        b.AddColumn<DateTime>(name: "SmsNotifiedAtUtc", table: "BillingForms", type: "timestamp with time zone", nullable: true);
        b.CreateIndex(name: "IX_BillingForms_TenantId_BillingPeriodStart", table: "BillingForms",
            columns: new[] { "TenantId", "BillingPeriodStart" }, unique: true,
            filter: "\"TenantId\" IS NOT NULL AND \"BillingPeriodStart\" IS NOT NULL");

        b.AddColumn<Guid>(name: "OwnerLawyerUserId", table: "Clients", type: "uuid", nullable: true);
        b.CreateIndex(name: "IX_Clients_OwnerLawyerUserId", table: "Clients", column: "OwnerLawyerUserId");
        // Safe legacy transfer: only clients whose active cases all have the SAME responsible lawyer
        // are assigned. Unassociated or mixed-owner clients remain admin-only until assigned.
        b.Sql(@"
UPDATE ""Clients"" AS c SET ""OwnerLawyerUserId"" = owner.""OwnerId""
FROM (
    SELECT ""ClientId"", MIN(""ResponsibleLawyerId""::text)::uuid AS ""OwnerId""
    FROM ""Cases""
    WHERE NOT ""IsDeleted"" AND ""ResponsibleLawyerId"" IS NOT NULL
    GROUP BY ""ClientId""
    HAVING COUNT(DISTINCT ""ResponsibleLawyerId"") = 1
) AS owner
WHERE c.""Id"" = owner.""ClientId"";");

        b.AddColumn<DateTime>(name: "AttendedAtUtc", table: "CalendarEvents", type: "timestamp with time zone", nullable: true);
        b.AddColumn<Guid>(name: "AttendedByUserId", table: "CalendarEvents", type: "uuid", nullable: true);
    }
    protected override void Down(MigrationBuilder b)
    {
        b.DropColumn(name: "AttendedByUserId", table: "CalendarEvents");
        b.DropColumn(name: "AttendedAtUtc", table: "CalendarEvents");
        b.DropIndex(name: "IX_Clients_OwnerLawyerUserId", table: "Clients");
        b.DropColumn(name: "OwnerLawyerUserId", table: "Clients");
        b.DropIndex(name: "IX_BillingForms_TenantId_BillingPeriodStart", table: "BillingForms");
        foreach (var column in new[] { "AmountJod", "DueDate", "BillingPeriodStart", "PaidAtUtc", "PaidByUserId", "SmsNotifiedAtUtc" })
            b.DropColumn(name: column, table: "BillingForms");
        foreach (var column in new[] { "RecurringAmountJod", "BillingEveryMonths", "NextBillingDate", "AutoBillingEnabled", "SmsOptIn" })
            b.DropColumn(name: column, table: "Tenants");
    }
}
