using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Rounds;
using DiskiChallenge.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DiskiChallenge.API.Controllers;

[ApiController]
[Route("api/solo-games")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SoloGamesController(StartSoloGame startSoloGame) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<SoloGameResponse>> Create(CancellationToken cancellationToken,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CreateRoomRequest? request = null)
    {
        var rounds = request?.RoundCount ?? GameOptions.DefaultRounds;
        if (!GameOptions.IsValid(rounds))
            return Problem($"Choose between 1 and {GameOptions.MaximumRounds} rounds.", statusCode: 400);
        var durationSeconds = request?.RoundDurationSeconds ?? GameOptions.DefaultRoundDurationSeconds;
        if (!GameOptions.IsValidDuration(durationSeconds))
            return Problem($"Choose a round length between {GameOptions.MinimumRoundDurationSeconds} and {GameOptions.MaximumRoundDurationSeconds} seconds.", statusCode: 400);
        var game = await startSoloGame.ExecuteAsync(rounds, cancellationToken, durationSeconds);
        return game is null
            ? Problem("Could not start a game. Try again.", statusCode: 503)
            : StatusCode(StatusCodes.Status201Created, game);
    }
}
