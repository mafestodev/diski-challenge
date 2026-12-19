using DiskiChallenge.Core.Rounds;
using Microsoft.AspNetCore.Mvc;

namespace DiskiChallenge.API.Controllers;

[ApiController]
[Route("api/game-options")]
public sealed class GameOptionsController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        DefaultRounds = GameOptions.DefaultRounds,
        MinimumRounds = GameOptions.MinimumRounds,
        MaximumRounds = GameOptions.MaximumRounds,
        DefaultRoundDurationSeconds = GameOptions.DefaultRoundDurationSeconds,
        MinimumRoundDurationSeconds = GameOptions.MinimumRoundDurationSeconds,
        MaximumRoundDurationSeconds = GameOptions.MaximumRoundDurationSeconds
    });
}
