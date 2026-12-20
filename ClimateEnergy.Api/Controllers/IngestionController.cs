using ClimateEnergy.Api.Services.Ingestion;
using Microsoft.AspNetCore.Mvc;

namespace ClimateEnergy.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class IngestionController : ControllerBase
{
    private readonly OpenMeteoIngestionService _weatherIngestion;
    private readonly EnergyIngestionService _energyIngestion;

    public IngestionController(
        OpenMeteoIngestionService weatherIngestion,
        EnergyIngestionService energyIngestion)
    {
        _weatherIngestion = weatherIngestion;
        _energyIngestion = energyIngestion;
    }

    [HttpPost("weather/sync")]
    public async Task<ActionResult<IngestionSummary>> SyncWeather(
        [FromQuery] int pastDays = 1,
        [FromQuery] int forecastDays = 1,
        CancellationToken cancellationToken = default)
    {
        if (pastDays is < 0 or > 92)
        {
            return BadRequest("pastDays must be between 0 and 92.");
        }

        if (forecastDays is < 0 or > 16)
        {
            return BadRequest("forecastDays must be between 0 and 16.");
        }

        var summary = await _weatherIngestion.SyncActiveStationsAsync(pastDays, forecastDays, cancellationToken);
        return Ok(summary);
    }

    [HttpPost("energy/sync")]
    public async Task<ActionResult<IngestionSummary>> SyncEnergy(
        [FromQuery] string countryCode = "de",
        [FromQuery] int pastDays = 1,
        [FromQuery] int forecastDays = 1,
        [FromQuery] bool saveCsvSnapshot = true,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(countryCode) || countryCode.Trim().Length is < 2 or > 5)
        {
            return BadRequest("countryCode must be a 2 to 5 character country code (e.g. 'de', 'fr', 'es').");
        }

        if (pastDays is < 0 or > 30)
        {
            return BadRequest("pastDays must be between 0 and 30.");
        }

        if (forecastDays is < 0 or > 7)
        {
            return BadRequest("forecastDays must be between 0 and 7.");
        }

        var summary = await _energyIngestion.SyncActiveStationsAsync(
            countryCode,
            pastDays,
            forecastDays,
            saveCsvSnapshot,
            cancellationToken);

        return Ok(summary);
    }
}