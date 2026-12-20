import { useEffect, useState } from 'react';
import type { GameView, ServerClock, Session } from './types';
import type { ConnectionStatus } from './useLobby';
import { canControlGame, canSubmitGuess } from './session';
import { GuessForm } from '../player/GuessForm';

type Props = {
  game: GameView;
  clock: ServerClock;
  session: Session;
  status: ConnectionStatus;
  busy: boolean;
  commandError: string;
  onNext: () => void;
  refresh: () => Promise<void>;
};

function formatTime(totalSeconds: number): string {
  const minutes = Math.floor(totalSeconds / 60);
  const seconds = totalSeconds % 60;
  return `${minutes}:${String(seconds).padStart(2, '0')}`;
}

export function RoundPanel({ game, clock, session, status, busy, commandError, onNext, refresh }: Props) {
  const [tick, setTick] = useState(performance.now());
  useEffect(() => {
    window.scrollTo(0, 0);
    const interval = setInterval(() => setTick(performance.now()), 100);
    return () => clearInterval(interval);
  }, []);

  const { round } = game;
  const serverNow = clock.serverMs + (tick - clock.monotonicMs);
  const millisecondsLeft = game.status === 'Playing'
    ? Math.max(0, Date.parse(round.endsAt) - serverNow) : 0;
  const secondsLeft = Math.ceil(millisecondsLeft / 1000);
  const expired = millisecondsLeft === 0;
  const duration = Date.parse(round.endsAt) - Date.parse(round.startsAt);
  const progress = duration > 0 ? Math.min(100, millisecondsLeft / duration * 100) : 0;
  const warningAt = Math.min(30, Math.ceil((duration / 1000) * 0.25));
  const timerState = game.status !== 'Playing' ? '' :
    secondsLeft <= 10 ? 'is-critical' :
    secondsLeft <= warningAt ? 'is-warning' : '';

  useEffect(() => {
    if (!expired || game.status !== 'Playing') return;
    // Ask the server to reveal the result, including after clock drift or a missed response.
    void refresh();
    const interval = setInterval(() => void refresh(), 1000);
    return () => clearInterval(interval);
  }, [expired, game.status, round.id, refresh]);

  return (
    <section className={'card round-card' + (game.status !== 'Playing' ? ' is-complete' : '')} aria-labelledby="round-title">
      <div className="round-heading">
        <div className="round-question">
          <h1 id="round-title">{game.status === 'Playing' ? 'Who am I?' : 'Round complete'}</h1>
          <p className="round-prompt">I have played alongside these players at club level.</p>
        </div>
      </div>
      <div className={'timer-bar-row ' + timerState}>
        <div className="time-track" aria-hidden="true"><div style={{ width: progress + '%' }} /></div>
        <div className="countdown" role="timer" aria-label={secondsLeft + ' seconds remaining'}>
          {formatTime(secondsLeft)}
        </div>
      </div>
      <ul className="clues" aria-label="Teammate clues">
        {round.clues.map((clue, index) => <li className="clue-card" key={index + ':' + clue.player + ':' + clue.club}>
          <div className="clue-topline">
            <span>Player {String(index + 1).padStart(2, '0')}</span>
            <svg viewBox="0 0 24 24" width="19" height="19" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="1.4">
              <circle cx="12" cy="12" r="9" /><path d="m12 7 5 4-2 6H9l-2-6 5-4ZM12 3v4M21 10l-4 1M18 20l-3-3M6 20l3-3M3 10l4 1" />
            </svg>
          </div>
          <div className="clue-art" aria-hidden="true">
            <svg viewBox="0 0 120 112" fill="currentColor">
              <path d="M30 9h18c1 9 23 9 24 0h18l23 23-15 20-12-8v61H34V44l-12 8L7 32Z" />
              <path d="M49 10c0 9 22 9 22 0" fill="none" stroke="white" strokeOpacity=".65" strokeWidth="2" />
            </svg>
            <span className="clue-initials">{clue.player.trim().split(/\s+/).filter((_, i, words) => i === 0 || i === words.length - 1).map(word => Array.from(word)[0]).join('').toUpperCase()}</span>
          </div>
          <div className="clue-caption"><strong>{clue.player}</strong><span>{clue.club}</span></div>
        </li>)}
      </ul>
      {canSubmitGuess(session) && <GuessForm
        key={round.id} session={session} roundId={round.id} playerCatalogId={game.playerCatalogId}
        active={game.status === 'Playing' && !expired}
        progress={game.myProgress} refresh={refresh} />}
      <div className="round-resolution">
        {round.answer && <div className="round-answer">
          <div className="round-answer-copy" role="status">
            <p className="eyebrow">The answer</p><h2>{round.answer}</h2>
          </div>
          {game.status === 'BetweenRounds' && (canControlGame(session)
            ? <button className="button primary next-round" disabled={busy || status === 'Unavailable'} onClick={onNext}>
                {busy ? 'Starting…' : 'Next round'}
              </button>
            : <p className="muted">Waiting for the host.</p>)}
        </div>}
        {game.status === 'Playing' && expired && <p role="status">Checking the round result…</p>}
      </div>
      {commandError && <p className="error" role="alert">{commandError}</p>}
    </section>
  );
}
