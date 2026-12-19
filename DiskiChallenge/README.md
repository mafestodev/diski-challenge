# DiskiChallenge backend

Open DiskiChallenge.sln in Rider. The backend targets .NET 10.

- DiskiChallenge.API contains controllers and application startup.
- DiskiChallenge.Core contains entities, shared contracts, services, repositories, and EF Core persistence.
- DiskiChallenge.UnitTests contains isolated xUnit tests for Core. Its in-memory repository is a test double.

## Local database setup

Start Docker Desktop. From this solution directory:

1. Copy .env.example to .env and set POSTGRES_PASSWORD to a local password. Keep .env private. On the initial setup, a password was generated automatically in .env.
2. Run `docker compose up -d --wait`. PostgreSQL 17 listens on localhost:5433. Docker maps that to port 5432 inside the container.
3. Configure the API connection string with .NET user secrets. This was already done on the initial setup:

   ```sh
   dotnet user-secrets set "ConnectionStrings:QuizDatabase" "Host=localhost;Port=5433;Database=diski_challenge;Username=diski;Password=YOUR_LOCAL_PASSWORD" --project DiskiChallenge.API
   ```

   Use the same password as .env. Rider's Development launch profiles load user secrets automatically. On a deployed host, configure the environment variable ConnectionStrings__QuizDatabase instead.
4. Install the EF CLI if needed with `dotnet tool install --global dotnet-ef --version 10.0.4`. Keep the EF tooling on major version 10.
5. Apply the checked-in migration:

   ```sh
   dotnet ef database update --project DiskiChallenge.Core --startup-project DiskiChallenge.API -- --environment Development
   ```

6. Start DiskiChallenge.API in Rider. Use DiskiChallenge.API/DiskiChallenge.API.http to create a room, join it, and read the lobby using the returned host or player token. Match baseUrl to your launch profile. Restart the API and read the same room again to verify persistence.

The local connection string is already saved in user secrets and the initial migration is applied on this machine. Start at step 6 to try it.

## How persistence works

QuizDbContext maps Room and PlayerSession to Rooms and Players. Npgsql is the EF Core provider for PostgreSQL. RoomRepository implements IRoomRepository. The context and repository are scoped to each HTTP request.

A unique room-code index handles collisions. Players have a foreign key to their room and a unique index on room ID and normalized nickname. A join transaction locks the room row before checking nicknames and capacity, so simultaneous requests cannot exceed 20 players. Only token hashes are stored.

Room expiry is enforced on reads and joins. An expired room code can be reclaimed when creating a new room. General cleanup of expired rows is future work.

## Inspect the database

In Rider's Database window add a PostgreSQL data source:

- Host localhost, port 5433
- Database diski_challenge
- User diski
- Password from .env

Inspect Rooms, Players, and __EFMigrationsHistory in the public schema.

## Schema changes and tests

After changing an entity or its EF mapping, generate a new migration:

```sh
dotnet ef migrations add DescribeYourChange --project DiskiChallenge.Core --startup-project DiskiChallenge.API --output-dir Persistence/Migrations -- --environment Development
dotnet ef database update --project DiskiChallenge.Core --startup-project DiskiChallenge.API -- --environment Development
dotnet test DiskiChallenge.sln
```

Migrations run explicitly rather than automatically when the API starts. Check in generated migration files and the model snapshot.

Stop PostgreSQL with `docker compose stop`. Start it again with `docker compose up -d --wait`. The named volume keeps database data across container recreation. The password in .env initializes a new volume; editing it later does not change an existing database user's password.

## Live lobby notifications with SignalR

SignalR's server is included in ASP.NET Core; the API needs no additional server package.

Program.cs registers SignalR with AddSignalR, registers IRoomNotifier, and maps LobbyHub at /hubs/lobby. The same API process hosts HTTP controllers and persistent client connections.

1. The host creates a room over HTTP and keeps the host token.
2. A SignalR client connects to /hubs/lobby and invokes Subscribe(roomCode, sessionToken).
3. LobbyHub checks the token and room expiry through GetLobby, then adds that connection to a group named room:<internal-room-id>. Supplying a room code alone grants no subscription access. Each connection subscribes to one room at a time.
4. After Subscribe completes, the client fetches the HTTP lobby snapshot with its bearer token.
5. A player joins through the existing HTTP endpoint. JoinRoom commits through the repository and calls IRoomNotifier.
6. SignalRRoomNotifier uses IHubContext<LobbyHub> to send LobbyChanged with { roomId } to subscribers in that room. SignalR does not broadcast this event to other rooms.
7. The receiving client fetches the latest lobby over HTTP.

Clients cannot invoke a publish method on the hub. They can invoke Subscribe and Unsubscribe. A disconnect removes the connection from SignalR's groups; it does not remove the player from PostgreSQL.

Notification sends are best effort with a two-second timeout. Delivery failure is logged without failing an already committed join. A future browser client should refresh after reconnecting and periodically while the lobby is open to recover missed events.

### Browser client

The React client is implemented in ../web. Follow ../web/README.md to start Vite and test hosting and joining in separate tabs.

src/shared/useLobby.ts registers LobbyChanged before starting the connection, retries initial failures, resubscribes after reconnecting, and fetches a lobby snapshot every 15 seconds as a fallback. It stops the connection and cancels pending reads when the lobby view closes.

Vite forwards /api and /hubs to the API's HTTP profile on localhost:5270, including WebSocket upgrades.

This setup supports one API instance. Multiple instances require a shared SignalR delivery mechanism. PostgreSQL stores the durable room state independently of SignalR connections.

## Sample rounds

The AddRounds migration adds a Rounds table; AddGameNumbers scopes its unique index to (RoomId, GameNumber, Number) and a cascading foreign key to Rooms. It has been applied to this machine's local database.

- POST /api/rooms/{code}/start starts round 1 using the host bearer token. At least one player must have joined.
- POST /api/rooms/{code}/rounds/next accepts { "roundId": "<current-round-id>" } and the host token. The deadline must have passed.
- GET /api/rooms/{code} includes serverNow and game, which is null before a game begins.
- RoundStarted is sent through SignalR after a successful start or advance.

RoundRepository locks the room row while authorizing and starting a round. This serializes concurrent start and join commands. A duplicate initial start or a stale advance returns 409.

QuestionBanks supplies 87 reviewed questions for new games and retains the five stable sample questions for existing games. Each question has four teammate clues and a private answer. RoundViewFactory includes the answer only when server time reaches EndsAt. Refreshing or restarting the server retains the saved round and its original deadline. No background timer is required; snapshots derive Playing, BetweenRounds, or Finished from that deadline.

The sample question pack lives on the backend. The answer is not sent to the browser during an active round. Player guess submission and time-based scoring are implemented.


## Guess submission and scoring

The AddGuesses migration has been applied locally. Guesses stores the player session ID, round ID, selected football player ID, attempt number, server receipt time, correctness, points, and request ID.

- GET /api/players returns the sample autocomplete catalog. It contains names and IDs with no association to questions.
- POST /api/rooms/{code}/guesses requires a player bearer token and a body containing roundId, requestId, and playerId.
- The controller records receivedAt before database access. The client supplies no timing or score.
- Each player has three attempts per round. A correct guess locks that player's further attempts. Other players continue until the 35-second deadline.
- Scoring decreases linearly from 500 at the start toward 100 at the deadline, using integer points. A correct answer halfway through earns 300. New guesses received at or after the deadline are rejected.
- A transaction locks the room row, validates the current round and remaining attempts, and saves the guess. Unique indexes enforce request identity, attempt numbers, and at most one correct result per player per round.
- Repeating the same request ID and payload returns the original result, including after a deadline or round advancement. Reusing it for another guess returns 409.
- The room snapshot includes myProgress only for the requesting player. Raw guesses, other players' private progress, and session token hashes are never included in it.
- Shared scores include completed rounds only. At each deadline, players see their round points and cumulative totals. The scores are summed from saved correct guesses.
- GuessSubmitted sends only a room ID after persistence. Browsers refresh their own authorized snapshot to recover updated progress.

The sample pack has three questions with four teammate clues each. The public autocomplete catalog has 20 football players.


## Final results and same-room replay

When the final round's deadline passes, the snapshot reports game.status as Finished. The React results screen displays the completed game's leaderboard. Refreshing returns the same result from PostgreSQL.

POST /api/rooms/{code}/replay accepts { "finishedRoundId": "<final-round-id>" } with the host bearer token. It requires the latest game to be finished and the supplied ID to identify its last round. Missing authentication returns 401, a player token returns 403, and unfinished or stale requests return 409.

ReplayGame calls RoundRepository.ReplayAsync. The transaction locks the room, creates round 1 with GameNumber incremented, then commits before sending RoundStarted. Simultaneous replay requests create one game. Room codes, player IDs, nicknames, and tokens remain valid.

Current-game reads sort rounds by GameNumber and then Number. Shared score totals include only the current game number. New round IDs give players fresh attempts and prevent delayed previous-game guesses or next-round commands from changing the new game. Previous rounds and guesses remain stored, so existing guess receipts can still be recovered. Game history has no separate API or UI yet.

The AddGameNumbers migration assigns existing rounds to game 1. It has been applied locally. Replay uses the selected number of sample questions and retains the room's original two-hour expiry.

## Configurable round counts

`GET /api/game-options` returns the default (5) and available range (currently 1–87). `POST /api/rooms` accepts `{ "roundCount": 5 }`; an empty body remains supported and defaults to five. The count appears in room creation and lobby responses. Hosts choose it before creating the room.

Each saved round records `TotalRounds`, so completion uses the game's configured count rather than the catalogue length. The `AddRoundConfiguration` migration preserves existing games as three rounds; new rooms default to five. Apply migrations before running the updated API.

`POST /api/rooms/{code}/replay` accepts `{ "finishedRoundId": "...", "roundCount": 2 }`. Omitting the count retains the room's selection. Only the host can replay; completion and stale-game checks still apply. A successful replay updates the room selection and creates a new game with that count. Old game records keep their original totals. Unsupported counts return 400.

New games use 87 reviewed Transfermarkt questions; the five-question sample catalogue remains available for saved sample rounds. See `../tools/data-prep/README.md` for generation, match evidence, ambiguity checks and review instructions. Autocomplete now uses the matching 2,500-player catalogue for reviewed rounds and the original 20-player catalogue for saved sample rounds.

## Reviewed questions and autocomplete

The server embeds a versioned JSON bank in `DiskiChallenge.Core/Rounds/Data`. This keeps deployment simple: no dataset download, Python runtime or database question import is required to run the app. PostgreSQL continues to store rooms, rounds, player sessions and guesses. The approved questions and matching player catalogue are shipped together in the Core assembly and validated at startup.

The `AddQuestionBankVersion` migration adds `Rounds.QuestionBankId`, defaulting existing records to `sample-v1`. Apply it before starting the updated API. New games and replays use `transfermarkt-reviewed-v1`; active saved sample games continue with their original question order, totals, IDs and answers.

`GameView.playerCatalogId` tells the frontend which catalogue to request with `GET /api/players?catalog=...`. The endpoint defaults to the current catalogue and returns 404 for unknown versions. Only IDs, names and distinct display labels are public. Answers remain server-side until the round deadline. Guess validation resolves the active bank before checking player membership; receipt recovery happens first so retries still work across a replay/bank switch.

Host configuration remains five rounds by default, now allowing 1–87. Current-bank rounds choose a random unused question, preferring unseen questions in the room across replays. Each game can use all 87 without repeating. Original room expiry, 35-second rounds, three attempts and time-based scoring are unchanged.

See `DiskiChallenge.Core/Rounds/Data/README.md` for export commands, source provenance, version retention and privacy boundaries. The exporter excludes all 13 held questions. Review difficulty labels remain provisional and are not used in runtime selection.

## Early round completion

The `AddEarlyRoundCompletion` migration adds nullable `Rounds.CompletedAt`. After an accepted guess, the server checks every player currently registered in the room. A player is finished after a correct answer or all three attempts. When everyone is finished, the last guess and early-completion timestamp commit in the same room-locked transaction. Joins and other guesses use that lock too, so a player joining before completion is included. The host is not counted unless they also joined as a player.

Snapshots immediately reveal the answer and completed scores, and the existing `GuessSubmitted` SignalR notification refreshes all clients. The public timer stops at the early completion time. A nonfinal round enters `BetweenRounds`, allowing the host to advance immediately; the final round enters `Finished`, allowing replay. The original 35-second deadline remains saved, and points still use elapsed time from the original start. New guesses after completion are rejected; retries of previously accepted requests still recover the original receipt.

A wrong guess with attempts remaining does not count as finished. A player who has not finished, including a disconnected player still in the roster, keeps the round open until the normal deadline. A player joining after completion cannot reopen the round.
