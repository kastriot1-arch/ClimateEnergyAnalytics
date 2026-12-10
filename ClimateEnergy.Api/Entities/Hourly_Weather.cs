using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ClimateEnergy.Api.Entities
{
    [Index(nameof(station_id), nameof(recorded_at), IsUnique = true)]
    public class Hourly_Weather
    {
        [Key]
        public long weather_id { get; set; }
        public int station_id { get; set; }
        [ForeignKey("station_id")]
        public Stations? Station { get; set; }

        public DateTimeOffset recorded_at { get; set; } = DateTimeOffset.UtcNow;
        [Column(TypeName = "decimal(5,2)")]
        public decimal temperature_2m_c { get; set; }
        [Column(TypeName = "decimal(5,2)")]
        public decimal relative_humidity_pct { get; set; }
        [Column(TypeName = "decimal(6,2)")]
        public decimal wind_speed_10m_ms { get; set; }
        [Column(TypeName = "decimal(6,2)")]
        public decimal wind_speed_100m_ms { get; set; }
        [Column(TypeName = "decimal(5,2)")]
        public decimal wind_direction_deg { get; set; }
        [Column(TypeName = "decimal(7,2)")]
        public decimal shortwave_radiation_wm2 { get; set; }
        [Column(TypeName = "decimal(7,2)")]
        public decimal direct_radiation_wm2 { get; set; }
        [Column(TypeName = "decimal(5,2)")]
        public decimal cloud_cover_pct { get; set; }
        [Column(TypeName = "decimal(6,2)")]
        public decimal precipitation_mm { get; set; }
        public bool is_interpolated { get; set; } = false;
        public DateTimeOffset ingested_at { get; set; } = DateTimeOffset.UtcNow;


    
    }
}
