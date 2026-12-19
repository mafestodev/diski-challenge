using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Rounds;
using Microsoft.AspNetCore.Mvc;

namespace DiskiChallenge.API.Controllers;

[ApiController]
[Route("api/players")]
public sealed class PlayersController : ControllerBase
{
    [HttpGet]
    public ActionResult<IReadOnlyList<PlayerOption>> Get([FromQuery] string? catalog = null)
    {
        var bank = QuestionBanks.TryGet(catalog ?? QuestionBanks.CurrentId);
        return bank is null ? NotFound() : Ok(bank.Players);
    }
}
