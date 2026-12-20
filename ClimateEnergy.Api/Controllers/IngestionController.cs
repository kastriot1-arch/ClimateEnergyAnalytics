using ClimateEnergy.Api.Services.Ingestion;
using Microsoft.AspNetCore.Mvc;

namespace ClimateEnergy.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class IngestionController : ControllerBase
{
    private readonly OpenMeteoIngestionService _weatherIngestion;

    public IngestionController(OpenMeteoIngestionService weatherIngestion)
    {
        _weatherIngestion = weatherIngestion;
    }

    [HttpPost("weather/sync")]
    public async Task<ActionResult<IngestionSummary>> SyncWeather(
        [FromQuery] int pastDays = 1,
        [FromQuery] int forecastDays = 1,
        CancellationToken cancellationToken = default)
    {
        var summary = await _weatherIngestion.SyncActiveStationsAsync(pastDays, forecastDays, cancellationToken);
        return Ok(summary);
    }
}