using System;
using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LawyerAssistant.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261014120000_AddScheduledCaseNotes")]
public class AddScheduledCaseNotes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<DateTime>(
            name: "ScheduledForUtc", table: "CaseNotes", type: "timestamp with time zone", nullable: true);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(name: "ScheduledForUtc", table: "CaseNotes");
}
