import { useEffect, useState } from 'react';
import { RoundCountPicker } from './RoundCountPicker';
import { canControlGame } from './session';
import { rankPlayers } from './leaderboard';
import type { GameView, LobbyPlayer, Session } from './types';
import type { ConnectionStatus } from './useLobby';

type Props = {
  game: GameView;
  players: LobbyPlayer[];
  session: Session;
  status: ConnectionStatus;
  busy: boolean;
  error: string;
  roundCount: number;
  roundDurationSeconds: number;
  onReplay: (roundCount: number, roundDurationSeconds: number) => void;
};

export function ResultsScreen({ game, players, session, status, busy, error, onReplay, roundCount, roundDurationSeconds }: Props) {
  const [nextRoundCount, setNextRoundCount] = useState(roundCount);
  const [nextDurationSeconds, setNextDurationSeconds] = useState(roundDurationSeconds);
  useEffect(() => {
    window.scrollTo(0, 0);
  }, []);
  const ranked = rankPlayers(players);
  const solo = session.role === 'solo';
  const myScore = players.find(player => player.id === session.playerId)?.score ?? 0;
  const topScore = ranked[0]?.score ?? 0;
  const winners = topScore > 0 ? ranked.filter(player => player.rank === 1) : [];
  let headline = 'No points this time.';
  if (winners.length === 1) headline = winners[0].nickname + ' wins!';
  else if (winners.length > 1) headline = 'Shared first place';

  return (
    <section className="card results-screen" aria-labelledby="results-title">
      <div className="card-topline">
        <p className="eyebrow">{solo ? `Single player · Game ${game.gameNumber}` : `Room ${session.code} · Game ${game.gameNumber}`}</p>
        <span className={'connection ' + (status === 'Live' ? 'is-live' : '')} role="status">{status}</span>
      </div>
      <h1 id="results-title">{solo ? 'Game complete' : 'Results'}</h1>
      {solo ? <div className="solo-results">
        <p>Your score</p><strong>{myScore}<span>points</span></strong>
        <p>{game.totalRounds} {game.totalRounds === 1 ? 'round' : 'rounds'} completed</p>
      </div> : <>
      <div className="results-winner">
        <h2>{headline}</h2>
        {winners.length > 1 && <p className="winner-names">{winners.map(player => player.nickname).join(', ')}</p>}
        {topScore > 0 && <p className="winning-score">{topScore} points{winners.length > 1 ? ' each' : ''}</p>}
      </div>
      <div className="leaderboard-wrap">
        <table className="final-leaderboard">
          <caption>Leaderboard · {game.totalRounds} {game.totalRounds === 1 ? 'round' : 'rounds'} played</caption>
          <thead><tr><th scope="col">Place</th><th scope="col">Player</th><th scope="col">Points</th></tr></thead>
          <tbody>
            {ranked.map(player => <tr key={player.id}
              className={player.rank === 1 && topScore > 0 ? 'leaderboard-winner' : undefined}>
              <td>{player.rank}</td>
              <th scope="row">{player.nickname}
                {player.id === session.playerId && <span className="results-you">You</span>}
              </th>
              <td>{player.score}</td>
            </tr>)}
          </tbody>
        </table>
      </div>
      </>}
      {game.round.answer && <p className="last-answer">Last answer <strong>{game.round.answer}</strong></p>}
      <div className="replay-controls">
        {canControlGame(session) ? <>
          <RoundCountPicker value={nextRoundCount} onChange={setNextRoundCount}
            durationSeconds={nextDurationSeconds} onDurationChange={setNextDurationSeconds} disabled={busy} />
          <button className="button primary" disabled={busy || status === 'Unavailable'} onClick={() => onReplay(nextRoundCount, nextDurationSeconds)}>
            {busy ? 'Starting game…' : 'Play again'}
          </button>
          <p>Scores reset for the next game.</p>
        </> : <p role="status">Waiting for the host.</p>}
        {error && <p className="error" role="alert">{error}</p>}
      </div>
    </section>
  );
}
