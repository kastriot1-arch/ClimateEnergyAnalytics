using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ClimateEnergy.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddWeatherEnergyDailytables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Daily_Aggregates",
                columns: table => new
                {
                    aggregate_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    station_id = table.Column<int>(type: "integer", nullable: false),
                    date_bucket = table.Column<DateOnly>(type: "date", nullable: false),
                    avg_temp_c = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    min_temp_c = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    max_temp_c = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    max_wind_speed_100m_ms = table.Column<decimal>(type: "numeric(6,2)", nullable: false),
                    total_solar_irradiance_whm2 = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    total_precipitation_mm = table.Column<decimal>(type: "numeric(7,2)", nullable: false),
                    total_solar_generated_mwh = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    total_wind_generated_mwh = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    capacity_utilization_pct = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    valid_hours_count = table.Column<short>(type: "smallint", nullable: false),
                    processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Daily_Aggregates", x => x.aggregate_id);
                    table.ForeignKey(
                        name: "FK_Daily_Aggregates_Stations_station_id",
                        column: x => x.station_id,
                        principalTable: "Stations",
                        principalColumn: "station_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Energy_Generation",
                columns: table => new
                {
                    energy_generation_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    station_id = table.Column<int>(type: "integer", nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    solar_output_mw = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    wind_output_mw = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    total_renewable_mw = table.Column<decimal>(type: "numeric(10,2)", nullable: false, computedColumnSql: "solar_output_mw + wind_output_mw", stored: true),
                    data_quality_flag = table.Column<string>(type: "text", nullable: true),
                    ingested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Energy_Generation", x => x.energy_generation_id);
                    table.ForeignKey(
                        name: "FK_Energy_Generation_Stations_station_id",
                        column: x => x.station_id,
                        principalTable: "Stations",
                        principalColumn: "station_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Hourly_Weather",
                columns: table => new
                {
                    weather_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    station_id = table.Column<int>(type: "integer", nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    temperature_2m_c = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    relative_humidity_pct = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    wind_speed_10m_ms = table.Column<decimal>(type: "numeric(6,2)", nullable: false),
                    wind_speed_100m_ms = table.Column<decimal>(type: "numeric(6,2)", nullable: false),
                    wind_direction_deg = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    shortwave_radiation_wm2 = table.Column<decimal>(type: "numeric(7,2)", nullable: false),
                    direct_radiation_wm2 = table.Column<decimal>(type: "numeric(7,2)", nullable: false),
                    cloud_cover_pct = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    precipitation_mm = table.Column<decimal>(type: "numeric(6,2)", nullable: false),
                    is_interpolated = table.Column<bool>(type: "boolean", nullable: false),
                    ingested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hourly_Weather", x => x.weather_id);
                    table.ForeignKey(
                        name: "FK_Hourly_Weather_Stations_station_id",
                        column: x => x.station_id,
                        principalTable: "Stations",
                        principalColumn: "station_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Regions_region_name",
                table: "Regions",
                column: "region_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Daily_Aggregates_station_id_date_bucket",
                table: "Daily_Aggregates",
                columns: new[] { "station_id", "date_bucket" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Energy_Generation_station_id_recorded_at",
                table: "Energy_Generation",
                columns: new[] { "station_id", "recorded_at" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Hourly_Weather_station_id_recorded_at",
                table: "Hourly_Weather",
                columns: new[] { "station_id", "recorded_at" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Daily_Aggregates");

            migrationBuilder.DropTable(
                name: "Energy_Generation");

            migrationBuilder.DropTable(
                name: "Hourly_Weather");

            migrationBuilder.DropIndex(
                name: "IX_Regions_region_name",
                table: "Regions");
        }
    }
}
