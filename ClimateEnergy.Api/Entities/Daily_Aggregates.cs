using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ClimateEnergy.Api.Entities
{
    [Index(nameof(station_id), nameof(date_bucket), IsUnique = true)]
    public class Daily_Aggregates
    {
        [Key]
        public long aggregate_id { get; set; }
        public int station_id { get; set; }
        [ForeignKey("station_id")]
        public Stations? Station { get; set; }
        public DateOnly date_bucket { get; set; }
        [Column(TypeName = "decimal(5,2)")]
        public decimal avg_temp_c { get; set; }
        [Column(TypeName = "decimal(5,2)")]
        public decimal min_temp_c { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal max_temp_c { get; set; }

        [Column(TypeName = "decimal(6,2)")]
        public decimal max_wind_speed_100m_ms { get; set; }
        
        [Column(TypeName = "decimal(10,2)")]
        public decimal total_solar_irradiance_whm2 { get; set; }
        [Column(TypeName = "decimal(7,2)")]
        public decimal total_precipitation_mm { get; set; }
        [Column(TypeName = "decimal(12,2)")]
        public decimal total_solar_generated_mwh { get; set; }
        [Column(TypeName = "decimal(12,2)")]
        public decimal total_wind_generated_mwh { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal capacity_utilization_pct { get; set; }

        public short valid_hours_count { get; set; }
        public DateTimeOffset processed_at { get; set; } = DateTimeOffset.UtcNow;
        
    }
}
