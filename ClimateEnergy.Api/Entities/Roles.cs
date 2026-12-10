using System.ComponentModel.DataAnnotations;
namespace ClimateEnergy.Api.Entities
{
    public class Roles
    {
        [Key]
        public int role_id { get; set; }
        public required string role_name { get; set; }

        public string? description { get; set; }
        public ICollection<Users> Users { get; set; } = new List<Users>();

    }
}
