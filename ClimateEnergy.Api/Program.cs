using ClimateEnergy.Api.Configuration;
using ClimateEnergy.Api.Services.Ingestion;
using ClimateEnergy.Api.Services.Kafka;
using Microsoft.EntityFrameworkCore;
using ClimateEnergy.Api.Data;

public partial class Program
{
    private static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllers();

        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

        builder.Services.Configure<KafkaSettings>(
            builder.Configuration.GetSection(KafkaSettings.SectionName));

        builder.Services.AddSingleton<IKafkaProducerService, KafkaProducerService>();
        builder.Services.AddHostedService<WeatherHourlyConsumerService>();
        builder.Services.AddHttpClient<OpenMeteoIngestionService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        builder.Services.AddHttpClient<EnergyIngestionService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        builder.Services.AddOpenApi();
        
       

        var app = builder.Build();

        using (var scope = app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await DbSeeder.SeedAsync(dbContext);
        }

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/openapi/v1.json", "ClimateEnergy API v1");
            });
        }

        app.UseHttpsRedirection();

        app.UseAuthorization();

        app.MapControllers();

        await app.RunAsync();
    }
}