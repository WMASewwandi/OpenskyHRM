using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpenskyHRM.Migrations.Master
{
    /// <inheritdoc />
    public partial class AddInitialMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Administrator");

            migrationBuilder.CreateTable(
                name: "Companies",
                schema: "Administrator",
                columns: table => new
                {
                    CompanyId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    BusinessEmail = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsTrial = table.Column<bool>(type: "bit", nullable: false),
                    CompanyDatabaseName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Username = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Country = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Companies", x => x.CompanyId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Companies_BusinessEmail",
                schema: "Administrator",
                table: "Companies",
                column: "BusinessEmail",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Companies_CompanyDatabaseName",
                schema: "Administrator",
                table: "Companies",
                column: "CompanyDatabaseName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Companies_Username",
                schema: "Administrator",
                table: "Companies",
                column: "Username",
                unique: true,
                filter: "[Username] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Companies",
                schema: "Administrator");
        }
    }
}
