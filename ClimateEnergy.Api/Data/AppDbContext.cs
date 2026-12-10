using ClimateEnergy.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClimateEnergy.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {
        }

        public DbSet<Roles> Roles { get; set; }
        public DbSet<Users> Users { get; set; }
        public DbSet<Audit_log> Audit_log { get; set; } 
        public DbSet<Stations> Stations { get; set; }
        public DbSet<Regions> Regions { get; set; }
        public DbSet<Energy_Generation> Energy_Generation { get; set; }
        public DbSet<Hourly_Weather> Hourly_Weather { get; set; }
        public DbSet<Daily_Aggregates> Daily_Aggregates { get; set; }
        public DbSet<Predictions> Predictions { get; set; }
        public DbSet<ML_Models> ML_Models { get; set; }
        public DbSet<Ingestion_dead_letter> Ingestion_dead_letter { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Roles>()
                .HasIndex(r => r.role_name)
                .IsUnique();

            modelBuilder.Entity<Users>()
                .HasIndex(u => u.username)
                .IsUnique();

            modelBuilder.Entity<Users>()
                .HasIndex(u => u.email)
                .IsUnique();

            modelBuilder.Entity<Stations>()
                .HasIndex(s => s.station_code)
                .IsUnique();

            modelBuilder.Entity<Regions>()
                .HasIndex(r => r.region_name)
                .IsUnique();

            modelBuilder.Entity<Users>()
                .HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.role_id)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Stations>()
                .HasOne(s => s.Region)
                .WithMany(r => r.Stations)
                .HasForeignKey(s => s.region_id)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Stations>()
                .HasOne(s => s.Creator)
                .WithMany(u => u.Stations)
                .HasForeignKey(s => s.created_by)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Energy_Generation>()
                .HasOne(eg => eg.Station)
                .WithMany(s => s.Energy_Generation)
                .HasForeignKey(eg => eg.station_id)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Energy_Generation>()
                .Property(eg => eg.total_renewable_mw)
                .HasComputedColumnSql("solar_output_mw + wind_output_mw", stored: true);

            modelBuilder.Entity<Hourly_Weather>()
                .HasOne(hw => hw.Station)
                .WithMany(s => s.Hourly_Weather)
                .HasForeignKey(hw => hw.station_id)
                .OnDelete(DeleteBehavior.Cascade);
                
            modelBuilder.Entity<Daily_Aggregates>()
                .HasOne(da => da.Station)
                .WithMany(s => s.Daily_Aggregates)
                .HasForeignKey(da => da.station_id)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Predictions>()
                .HasOne(p => p.Station)
                .WithMany(s => s.Predictions)
                .HasForeignKey(p => p.station_id)
                .OnDelete(DeleteBehavior.Cascade);

           modelBuilder.Entity<Predictions>()
                .HasOne(p => p.ML_Models)
                .WithMany(ml => ml.Predictions)
                .HasForeignKey(p => p.model_id)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
