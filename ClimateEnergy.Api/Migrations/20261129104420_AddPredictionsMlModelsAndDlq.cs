using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClimateEnergy.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPredictionsMlModelsAndDlq : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ML_Models",
                columns: table => new
                {
                    model_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    model_name = table.Column<string>(type: "text", nullable: false),
                    model_version = table.Column<string>(type: "text", nullable: false),
                    task_type = table.Column<string>(type: "text", nullable: false),
                    metrics_json = table.Column<string>(type: "jsonb", nullable: true),
                    trained_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_production = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ML_Models", x => x.model_id);
                });

            migrationBuilder.CreateTable(
                name: "Predictions",
                columns: table => new
                {
                    prediction_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    station_id = table.Column<int>(type: "integer", nullable: false),
                    model_id = table.Column<int>(type: "integer", nullable: false),
                    target_timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    predicted_solar_mw = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    predicted_wind_mw = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    weather_risk_class = table.Column<string>(type: "text", nullable: true),
                    risk_probability = table.Column<decimal>(type: "numeric(4,3)", nullable: true),
                    generated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Predictions", x => x.prediction_id);
                    table.ForeignKey(
                        name: "FK_Predictions_ML_Models_model_id",
                        column: x => x.model_id,
                        principalTable: "ML_Models",
                        principalColumn: "model_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Predictions_Stations_station_id",
                        column: x => x.station_id,
                        principalTable: "Stations",
                        principalColumn: "station_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ML_Models_model_name_model_version",
                table: "ML_Models",
                columns: new[] { "model_name", "model_version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Predictions_model_id",
                table: "Predictions",
                column: "model_id");

            migrationBuilder.CreateIndex(
                name: "IX_Predictions_station_id_model_id_target_timestamp",
                table: "Predictions",
                columns: new[] { "station_id", "model_id", "target_timestamp" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Predictions");

            migrationBuilder.DropTable(
                name: "ML_Models");
        }
    }
}
