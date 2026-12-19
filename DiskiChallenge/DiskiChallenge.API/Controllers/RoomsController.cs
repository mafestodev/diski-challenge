using DiskiChallenge.Core.Contracts;
using DiskiChallenge.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using DiskiChallenge.Core.Rounds;

namespace DiskiChallenge.API.Controllers;

[ApiController]
[Route("api/rooms")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RoomsController(CreateRoom createRoom, JoinRoom joinRoom, GetLobby getLobby, StartRound startRound, SubmitGuess submitGuess, TimeProvider clock, ReplayGame replayGame) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreateRoomResponse>> Create(CancellationToken cancellationToken,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CreateRoomRequest? request = null)
    {
        var count = request?.RoundCount ?? GameOptions.DefaultRounds;
        if (!GameOptions.IsValid(count))
            return Problem($"Choose between 1 and {GameOptions.MaximumRounds} rounds.", statusCode: 400);
        var durationSeconds = request?.RoundDurationSeconds ?? GameOptions.DefaultRoundDurationSeconds;
        if (!GameOptions.IsValidDuration(durationSeconds))
            return Problem($"Choose a round length between {GameOptions.MinimumRoundDurationSeconds} and {GameOptions.MaximumRoundDurationSeconds} seconds.", statusCode: 400);
        var room = await createRoom.ExecuteAsync(cancellationToken, count, roundDurationSeconds: durationSeconds);
        if (room is null)
            return Problem("Could not reserve a room code. Try again.", statusCode: 503);

        return StatusCode(StatusCodes.Status201Created, new CreateRoomResponse(
            room.RoomId, room.Code, $"/?room={room.Code}", room.HostToken, room.ExpiresAt, room.RoundCount, room.RoundDurationSeconds));
    }

    [HttpPost("{code}/join")]
    public async Task<ActionResult<JoinRoomResponse>> Join(
        string code, JoinRoomRequest request, CancellationToken cancellationToken)
    {
        var outcome = await joinRoom.ExecuteAsync(code, request.Nickname, cancellationToken);
        return outcome.Status switch
        {
            JoinStatus.Joined => Ok(new JoinRoomResponse(
                outcome.PlayerId!.Value, outcome.PlayerToken!, outcome.Lobby!)),
            JoinStatus.InvalidNickname => Problem("Enter a nickname with 1–24 characters.", statusCode: 400),
            JoinStatus.RoomUnavailable => Problem("Room not found or expired.", statusCode: 404),
            JoinStatus.NicknameTaken => Problem("That nickname is already taken.", statusCode: 409),
            JoinStatus.RoomFull => Problem("This room is full.", statusCode: 409),
            _ => throw new InvalidOperationException($"Unexpected join status: {outcome.Status}")
        };
    }

    [HttpGet("{code}")]
    public async Task<ActionResult<Lobby>> Get(string code, CancellationToken cancellationToken)
    {
        var tokenHash = GetTokenHash();
        if (tokenHash is null) return Unauthorized();

        var lobby = await getLobby.ExecuteAsync(code, tokenHash, cancellationToken);
        return lobby is null ? NotFound() : Ok(lobby);
    }

    [HttpPost("{code}/start")]
    public Task<ActionResult<Lobby>> Start(string code, CancellationToken cancellationToken) =>
        StartAsync(code, null, cancellationToken);

    [HttpPost("{code}/rounds/next")]
    public Task<ActionResult<Lobby>> Next(
        string code, NextRoundRequest request, CancellationToken cancellationToken) =>
        StartAsync(code, request.RoundId, cancellationToken);

    [HttpPost("{code}/guesses")]
    public async Task<ActionResult<GuessResponse>> Guess(
        string code, SubmitGuessRequest request, CancellationToken cancellationToken)
    {
        var receivedAt = clock.GetUtcNow();
        var tokenHash = GetTokenHash();
        if (tokenHash is null) return Unauthorized();

        var result = await submitGuess.ExecuteAsync(code, tokenHash, request, receivedAt, cancellationToken);
        return result.Status switch
        {
            GuessStatus.Accepted => Ok(result.Response),
            GuessStatus.InvalidRequest => Problem("Select a player and supply a valid round and request ID.", statusCode: 400),
            GuessStatus.RoomUnavailable => Problem("Room not found or expired.", statusCode: 404),
            GuessStatus.Forbidden => Problem("Join this room as a player to submit guesses.", statusCode: 403),
            GuessStatus.RoundClosed => Problem("This round has ended or changed.", statusCode: 409),
            GuessStatus.AttemptsExhausted => Problem("You have used all three guesses.", statusCode: 409),
            GuessStatus.AlreadyCorrect => Problem("You have already answered correctly this round.", statusCode: 409),
            GuessStatus.RequestConflict => Problem("That request ID was already used for a different guess.", statusCode: 409),
            _ => throw new InvalidOperationException($"Unexpected guess status: {result.Status}")
        };
    }

    [HttpPost("{code}/replay")]
    public async Task<ActionResult<Lobby>> Replay(
        string code, ReplayGameRequest request, CancellationToken cancellationToken)
    {
        var tokenHash = GetTokenHash();
        if (tokenHash is null) return Unauthorized();

        var result = await replayGame.ExecuteAsync(code, tokenHash, request.FinishedRoundId, cancellationToken, request.RoundCount, request.RoundDurationSeconds);
        if (result.Status == ReplayStatus.Started)
            return Ok(await getLobby.ExecuteAsync(code, tokenHash, cancellationToken));

        return result.Status switch
        {
            ReplayStatus.InvalidRoundCount => Problem($"Choose between 1 and {GameOptions.MaximumRounds} rounds.", statusCode: 400),
            ReplayStatus.InvalidRoundDuration => Problem($"Choose a round length between {GameOptions.MinimumRoundDurationSeconds} and {GameOptions.MaximumRoundDurationSeconds} seconds.", statusCode: 400),
            ReplayStatus.RoomUnavailable => Problem("Room not found or expired.", statusCode: 404),
            ReplayStatus.Forbidden => Problem("Only the host can play again.", statusCode: 403),
            ReplayStatus.NotFinished => Problem("Finish the current game before playing again.", statusCode: 409),
            ReplayStatus.StaleGame => Problem("The game has changed. Refresh the room.", statusCode: 409),
            ReplayStatus.NoPlayers => Problem("Invite at least one player before starting.", statusCode: 409),
            _ => throw new InvalidOperationException($"Unexpected replay status: {result.Status}")
        };
    }

    private async Task<ActionResult<Lobby>> StartAsync(
        string code, Guid? previousRoundId, CancellationToken cancellationToken)
    {
        var tokenHash = GetTokenHash();
        if (tokenHash is null) return Unauthorized();
        var result = await startRound.ExecuteAsync(code, tokenHash, previousRoundId, cancellationToken);
        if (result.Status == StartRoundStatus.Started)
            return Ok(await getLobby.ExecuteAsync(code, tokenHash, cancellationToken));

        return result.Status switch
        {
            StartRoundStatus.Forbidden => Problem("Only the host can start rounds.", statusCode: 403),
            StartRoundStatus.RoomUnavailable => Problem("Room not found or expired.", statusCode: 404),
            StartRoundStatus.NoPlayers => Problem("Invite at least one player before starting.", statusCode: 409),
            StartRoundStatus.AlreadyStarted => Problem("This game has already started.", statusCode: 409),
            StartRoundStatus.RoundInProgress => Problem("Wait for the current round to finish.", statusCode: 409),
            StartRoundStatus.StaleRound => Problem("The round has changed. Refresh the room.", statusCode: 409),
            StartRoundStatus.GameComplete => Problem("All rounds are complete.", statusCode: 409),
            _ => throw new InvalidOperationException($"Unexpected round status: {result.Status}")
        };
    }

    private string? GetTokenHash()
    {
        var authorization = Request.Headers.Authorization.ToString();
        return authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? RoomToken.Hash(authorization[7..])
            : null;
    }
}
