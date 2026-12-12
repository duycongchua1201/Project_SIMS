using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SIMS.Persistence.Data;

#nullable disable

namespace SIMS.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261210115000_AddMustChangePassword")]
public sealed class AddMustChangePassword : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<bool>(
            name: "MustChangePassword",
            table: "AspNetUsers",
            type: "bit",
            nullable: false,
            defaultValue: false);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(
            name: "MustChangePassword",
            table: "AspNetUsers");
}
