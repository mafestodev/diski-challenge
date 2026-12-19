# Diski Challenge frontend

React and TypeScript render the host and player screens. Vite runs the development server. @microsoft/signalr maintains the lobby connection, and qrcode.react draws the invite QR code locally.

## Start locally

Prerequisites: Node.js 22.12 or later, .NET 10, Docker Desktop, and the PostgreSQL setup in ../DiskiChallenge/README.md.

1. Start the database from ../DiskiChallenge:

   ```sh
   docker compose up -d --wait
   ```

2. Run DiskiChallenge.API in Rider with the **http** launch profile, listening on http://localhost:5270. Alternatively, from ../DiskiChallenge:

   ```sh
   dotnet run --project DiskiChallenge.API --launch-profile http
   ```

3. From this web folder:

   ```sh
   npm ci
   npm run dev
   ```

4. Open http://localhost:5173. Select **Host a room**. Open the invite in a separate tab or private window, enter a nickname, and join. Both screens should show **Live**, and the host roster should update immediately.
5. Refresh the player tab. Its session is restored from session storage.
6. Stop and restart the API to test reconnect recovery. The roster stays in PostgreSQL, and the browser resubscribes once the connection returns.

Use separate tabs for independent sessions. Tokens are stored per tab and are never included in invitation links. The host is a moderator, so creating a room does not add a player to the roster.

## Test on a phone

Open the frontend's **Network** address printed by Vite on the host computer first. Create the room there so its invite and QR code use the network address. Both devices must use the same network. A QR code generated from localhost refers to the scanning device's localhost.

Clipboard access may be unavailable over a network HTTP address; the visible invite address can be copied manually.

## Development proxy

vite.config.ts forwards /api and /hubs to localhost:5270, including WebSocket upgrades. This keeps HTTP commands and SignalR on the same browser origin.

To use a different backend address, set API_URL in an ignored .env.local file and restart Vite:

```text
API_URL=http://localhost:5280
```

The Vite proxy is development configuration. npm run build creates static frontend files in dist; deployment will need the API and hub routes forwarded by the production host.

## Files to read

- src/host/HostCard.tsx creates a room.
- src/player/JoinForm.tsx joins a room with a code and nickname.
- src/shared/LobbyView.tsx displays the invite, QR, connection state, and roster.
- src/shared/api.ts sends HTTP requests and surfaces server errors.
- src/shared/useLobby.ts subscribes to SignalR, refreshes after LobbyChanged, resubscribes on reconnect, retries initial failures, and fetches a fallback snapshot every 15 seconds.
- src/shared/session.ts saves and restores the current tab's session.

Exiting clears only the local session. It does not remove the player or close the room on the server. Rooms currently expire two hours after creation.

## Verify the production build

```sh
npm run build
```

## Start a sample game

1. Create a room and join it from a second tab.
2. The host's Start game button enables once a player has joined.
3. Start the game. Both clients receive RoundStarted and fetch round 1.
4. All four teammate clues appear together. The timer uses the server timestamp and deadline, with a monotonic browser clock between updates.
5. At the deadline, the browser fetches room state again. Only then does the API include the answer.
6. The host can select Start next round. The host chooses the round count, defaulting to five, with up to 87 reviewed questions.
7. After the final deadline, everyone sees the final results. The host can select Play again to start round 1 immediately in the same room.

RoundPanel renders the round. useLobby restores it after a refresh or reconnect. Late joiners see the current round and remaining time.

Starting, guessing, scoring, answer reveal, round progression, and the cumulative scoreboard are implemented.


## Try guessing

Join from two separate tabs or devices before the host starts. Each round displays four teammate clues. Search for a player, select a matching name with a mouse/touch or arrow keys and Enter, then submit. Typed text alone does not submit a guess.

You get three attempts. A correct answer immediately shows your points and locks your attempts for that round. The countdown continues for everyone. A later correct answer earns fewer points. When time expires, the shared scoreboard shows round points and cumulative totals. New rounds reset attempts.

Refresh a tab to restore attempts and points from PostgreSQL. If a submission response is lost, Retry guess uses the same request ID to recover the result. Pending request IDs are also saved per tab for recovery after refresh.

GuessForm.tsx owns autocomplete and submission feedback. RoomRepository creates the private progress and public scoreboard views. Guesses and points are validated and calculated by the API, not the browser.


## Final results

ResultsScreen.tsx replaces the round screen when game.status is Finished. It displays total points, positions, the winning player or joint winners, and the final round's answer. Equal scores share positions (for example, 1, 1, 3). If nobody scored, the screen says No points this time.

Only the host sees Play again. Players see a waiting message. The replay command includes the finished round ID, so delayed commands cannot reset a later game. After the server commits the new game, the existing SignalR connection refreshes the room and everyone returns to round 1. The room code and sessions are reused, with attempts and scores reset for the new game.

The reviewed question bank avoids repeats within a game and prefers unseen questions on replay. To test, finish the configured number of rounds, refresh the results page, then choose Play again and verify that a player can submit a fresh guess. Old results remain in PostgreSQL.

Run npm test for the final leaderboard's ordering and tie cases.

### Round configuration

The hosting card defaults to five rounds and loads the supported range from `/api/game-options`. Select the count before creating the room. The host can choose a different count on the results screen before playing again. Each round still lasts 35 seconds, with four clues revealed together and autocomplete guesses. The current reviewed bank permits 1–87 rounds, defaulting to five.

### Real player autocomplete

Each round supplies `playerCatalogId`; the form loads that version from `/api/players?catalog=...`. Reviewed rounds use 2,500 dataset player IDs. Saved sample games retain their 20-player catalogue. Search is case-insensitive, ignores accents and common letter variants such as ø/o, prioritises exact/prefix name matches and shows at most eight options. Duplicate names display nationality/birth-year/club context and ID. Submissions send the selected ID rather than free text. The full question bank and answer IDs are never bundled into the frontend.

### Early completion

Rounds finish as soon as every registered player answers correctly or uses all three guesses. The same live update reveals the answer and scores and stops the countdown. The host can advance immediately; final results and replay are available immediately after an early final round. Unfinished players retain their remaining time and guesses.
