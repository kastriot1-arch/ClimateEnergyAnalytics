using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ClimateEnergy.Api.Entities
  
{
    [Index(nameof(model_name), nameof(model_version), IsUnique = true)]
    public class ML_Models
    {
        [Key]   
        public int model_id { get; set; }
        public required string model_name { get; set; }
        public required string model_version { get; set; }
        public required string task_type { get; set; }
        [Column(TypeName = "jsonb")]
        public string? metrics_json { get; set; }
        public DateTimeOffset trained_at { get; set; } = DateTimeOffset.UtcNow;
        public bool is_production { get; set; }
        public ICollection<Predictions> Predictions { get; set; } = new List<Predictions>();
    }
}
