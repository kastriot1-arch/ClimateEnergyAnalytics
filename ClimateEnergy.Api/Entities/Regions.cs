using System.ComponentModel.DataAnnotations;

namespace ClimateEnergy.Api.Entities
{
    public class Regions
    {
        [Key]
        public int region_id { get; set; }
        public required string country_code { get; set; }
        public required string region_name { get; set; }
        public required string timezone { get; set; }

        public ICollection<Stations> Stations { get; set; } = new List<Stations>();
            
    }
}
