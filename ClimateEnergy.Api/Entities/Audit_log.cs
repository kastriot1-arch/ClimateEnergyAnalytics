using System.Net;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClimateEnergy.Api.Entities
{
    public class Audit_log
    {
        [Key]
        public long audit_id { get; set; }
        public Guid? user_id { get; set; }
        [ForeignKey("user_id")]
        public Users? User { get; set; }
        public required string action_type { get; set; }
        public required string target_table { get; set; }
        public string? target_record_id { get; set; }
        [Column(TypeName = "jsonb")]
        public string? old_values { get; set; }
        [Column(TypeName = "jsonb")]
        public string? new_values { get; set; }
        public IPAddress? ip_address { get; set; }
        public DateTimeOffset executed_at { get; set; } = DateTimeOffset.UtcNow;

    }
}
