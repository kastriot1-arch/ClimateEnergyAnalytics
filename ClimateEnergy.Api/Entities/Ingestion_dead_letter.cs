using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ClimateEnergy.Api.Entities
{
    public class Ingestion_dead_letter
    {
        [Key]
        public long dlq_id { get; set; }
        public string? source_topic { get; set; }
        [Column(TypeName = "jsonb")]
        public string? raw_payload { get; set; }
        public string? error_reason { get; set; }
        public DateTimeOffset failed_at { get; set; } = DateTimeOffset.UtcNow;
    }
}
