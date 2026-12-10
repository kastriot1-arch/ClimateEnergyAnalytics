using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClimateEnergy.Api.Migrations
{
    /// <inheritdoc />
    public partial class FixStationsCreatorFk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Stations_Users_Usersuser_id",
                table: "Stations");

            migrationBuilder.DropIndex(
                name: "IX_Stations_Usersuser_id",
                table: "Stations");

            migrationBuilder.DropColumn(
                name: "Usersuser_id",
                table: "Stations");

            migrationBuilder.AlterColumn<Guid>(
                name: "created_by",
                table: "Stations",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateIndex(
                name: "IX_Stations_created_by",
                table: "Stations",
                column: "created_by");

            migrationBuilder.AddForeignKey(
                name: "FK_Stations_Users_created_by",
                table: "Stations",
                column: "created_by",
                principalTable: "Users",
                principalColumn: "user_id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Stations_Users_created_by",
                table: "Stations");

            migrationBuilder.DropIndex(
                name: "IX_Stations_created_by",
                table: "Stations");

            migrationBuilder.AlterColumn<Guid>(
                name: "created_by",
                table: "Stations",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Usersuser_id",
                table: "Stations",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Stations_Usersuser_id",
                table: "Stations",
                column: "Usersuser_id");

            migrationBuilder.AddForeignKey(
                name: "FK_Stations_Users_Usersuser_id",
                table: "Stations",
                column: "Usersuser_id",
                principalTable: "Users",
                principalColumn: "user_id");
        }
    }
}
