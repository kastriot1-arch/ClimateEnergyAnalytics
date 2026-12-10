using System.Net;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClimateEnergy.Api.Entities
{
    public class Stations

    {
        [Key]
        public int station_id { get; set; }
        public int region_id { get; set; }
        [ForeignKey("region_id")]
        public Regions? Region { get; set; }
        public required string station_code { get; set; }
        public required string station_name { get; set; }
        [Column(TypeName = "numeric(8,5)")]
        public decimal latitude { get; set; }
        [Column(TypeName = "numeric(8,5)")]
        public decimal longitude { get; set; }
        [Column(TypeName = "numeric(6,2)")]
        public decimal elevation_m { get; set; }
        [Column(TypeName = "numeric(10,2)")]
        public decimal solar_capacity_mw { get; set; }
        [Column(TypeName = "numeric(10,2)")]
        public decimal wind_capacity_mw { get; set; }
        public required string status { get; set; }
        public Guid? created_by { get; set; }
        [ForeignKey("created_by")]
        public Users? Creator { get; set; }
        public DateTimeOffset created_at { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset updated_at { get; set; } = DateTimeOffset.UtcNow;

        public ICollection<Energy_Generation> Energy_Generation { get; set; } = new List<Energy_Generation>();
        public ICollection<Hourly_Weather> Hourly_Weather { get; set; } = new List<Hourly_Weather>();
        public ICollection<Daily_Aggregates> Daily_Aggregates { get; set; } = new List<Daily_Aggregates>();
        public ICollection<Predictions> Predictions { get; set; } = new List<Predictions>();



    }
}
