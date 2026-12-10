using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ClimateEnergy.Api.Entities

{
     [Index(nameof(station_id), nameof(recorded_at), IsUnique = true)]
public class Energy_Generation
    {
        [Key]
        public long energy_generation_id { get; set; }
        public int station_id { get; set; }
        [ForeignKey("station_id")]
        public Stations? Station { get; set; }

        public DateTimeOffset recorded_at { get; set; } = DateTimeOffset.UtcNow;
        [Column(TypeName = "decimal(10,2)")]
        public decimal solar_output_mw { get; set; }
        [Column(TypeName = "decimal(10,2)")]
        public decimal wind_output_mw { get; set; }
        [Column(TypeName = "decimal(10,2)")]

        public decimal total_renewable_mw { get; private set; }

        public string? data_quality_flag { get; set; }

        public DateTimeOffset ingested_at { get; set; } = DateTimeOffset.UtcNow;


    }
}
