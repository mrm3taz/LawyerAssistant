using System;
using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace LawyerAssistant.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261018130000_AddCaseSearchFields")]
public sealed class AddCaseSearchFields : Migration
{
    protected override void Up(MigrationBuilder b)
    {
        b.AddColumn<string>(name: "JudicialJurisdiction", table: "Cases",
            type: "character varying(150)", maxLength: 150, nullable: true);
        b.AddColumn<string>(name: "CourtRegister", table: "Cases",
            type: "character varying(150)", maxLength: 150, nullable: true);
    }

    protected override void Down(MigrationBuilder b)
    {
        b.DropColumn(name: "JudicialJurisdiction", table: "Cases");
        b.DropColumn(name: "CourtRegister", table: "Cases");
    }
}
