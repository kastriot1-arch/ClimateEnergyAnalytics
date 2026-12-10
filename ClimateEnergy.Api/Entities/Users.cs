using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace ClimateEnergy.Api.Entities
{
    public class Users
    {
        [Key]
        public Guid user_id { get; set; }
        public int role_id { get; set; }
        [ForeignKey("role_id")]
        public Roles? Role { get; set; }
        public required string username { get; set; }
        public required string email { get; set; }

        public bool is_active { get; set; } = true;
        public DateTimeOffset created_at { get; set; } = DateTimeOffset.UtcNow;

        public DateTimeOffset? last_login_at { get; set; } = DateTimeOffset.UtcNow;
        public ICollection<Audit_log> Audit_log { get; set; } = new List<Audit_log>();
        public ICollection<Stations> Stations { get; set; } = new List<Stations>();

    }
}

