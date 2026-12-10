using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ClimateEnergy.Api.Entities
{
    [Index(nameof(station_id), nameof(model_id), nameof(target_timestamp), IsUnique = true)]
    public class Predictions
    {
        [Key]
        public long prediction_id { get; set; }
        public int station_id { get; set; }
        [ForeignKey("station_id")]
        public Stations? Station { get; set; }
        public int model_id { get; set; }
        [ForeignKey("model_id")]
        public ML_Models? ML_Models { get; set; }
        public DateTimeOffset target_timestamp { get; set; } = DateTimeOffset.UtcNow;
        [Column(TypeName = "decimal(10, 2)")]
        public decimal? predicted_solar_mw { get; set; }
        [Column(TypeName = "decimal(10, 2)")]
        public decimal? predicted_wind_mw { get; set; }
        public string? weather_risk_class { get; set; }
        [Column(TypeName = "decimal(4, 3)")]
        public decimal? risk_probability { get; set; }
        public DateTimeOffset generated_at { get; set; } = DateTimeOffset.UtcNow;


    }
}
