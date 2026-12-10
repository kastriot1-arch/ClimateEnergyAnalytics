using ClimateEnergy.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClimateEnergy.Api.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(AppDbContext context)
        {
            if (!await context.Roles.AnyAsync())
            {
                context.Roles.AddRange(
                    new Roles { role_name = "Admin" },
                    new Roles { role_name = "Analyst" },
                    new Roles { role_name = "Ingestor" }
                );
                await context.SaveChangesAsync();   
            }

            var adminRole = await context.Roles.FirstAsync(r => r.role_name == "Admin");

            if (!await context.Users.AnyAsync(u => u.username == "system_admin"))
            {
                context.Users.Add(new Users
                {
                    user_id = Guid.NewGuid(),
                    role_id = adminRole.role_id,
                    username = "system_admin",
                    email = "admin@climateenergy.local",
                    is_active = true
                });
                await context.SaveChangesAsync();
            }

            if (!await context.Regions.AnyAsync())
            {
                context.Regions.AddRange(
                     new Regions { region_name = "North", country_code = "US", timezone = "America/New_York" },
                     new Regions { region_name = "Central", country_code = "US", timezone = "America/Chicago" },
                     new Regions { region_name = "South", country_code = "US", timezone = "America/Los_Angeles" }
                );
                await context.SaveChangesAsync();
            }

            var northRegion = await context.Regions.FirstAsync(r => r.region_name == "North");
            var adminUser = await context.Users.FirstAsync(u => u.username == "system_admin");

            if (!await context.Stations.AnyAsync(s => s.station_code == "STN-001"))
            {
                context.Stations.Add(new Stations
                {
                    station_code = "STN-001",
                    region_id = northRegion.region_id,
                    created_by = adminUser.user_id,
                    station_name = "North Station 1",
                    status = "Active"
                });
                await context.SaveChangesAsync();
            }

            if (!await context.ML_Models.AnyAsync(m => m.model_name == "ridge_energy" && m.model_version == "v1.0"))
            {
                context.ML_Models.AddRange(
                    new ML_Models
                    {
                        model_name = "ridge_energy",
                        model_version = "v1.0",
                        task_type = "regression",
                        is_production = true
                    },
                    new ML_Models
                    {
                        model_name = "logreg_weather_risk",
                        model_version = "v1.0",
                        task_type = "classification",
                        is_production = true
                    }
                );
                await context.SaveChangesAsync();
            }
        }
    }
}