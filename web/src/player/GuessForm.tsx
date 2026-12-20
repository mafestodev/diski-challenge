import { ResultIndicator } from '../shared/ResultIndicator';
import { useEffect, useMemo, useState, type FormEvent, type KeyboardEvent } from 'react';
import { ApiError, getPlayers, submitGuess } from '../shared/api';
import type { GuessRequest, GuessResponse, PlayerOption, PlayerRoundProgress, Session } from '../shared/types';

import { findPlayerMatches, playerLabel } from './playerSearch';

// getRandomValues also works on a phone using a local network HTTP address.
function requestId() {
  const bytes = crypto.getRandomValues(new Uint8Array(16));
  bytes[6] = (bytes[6] & 15) | 64;
  bytes[8] = (bytes[8] & 63) | 128;
  const hex = Array.from(bytes, byte => byte.toString(16).padStart(2, '0')).join('');
  return [hex.slice(0, 8), hex.slice(8, 12), hex.slice(12, 16), hex.slice(16, 20), hex.slice(20)].join('-');
}

function readPending(key: string, roundId: string): GuessRequest | null {
  try {
    const value = JSON.parse(sessionStorage.getItem(key) ?? 'null');
    return value?.roundId === roundId && typeof value.requestId === 'string' &&
      Number.isInteger(value.playerId) ? value : null;
  } catch {
    return null;
  }
}

type Props = {
  session: Session;
  roundId: string;
  playerCatalogId: string;
  active: boolean;
  progress: PlayerRoundProgress | null;
  refresh: () => Promise<void>;
};

export function GuessForm({ session, roundId, playerCatalogId, active, progress, refresh }: Props) {
  const storageKey = 'diski-guess:' + session.playerId + ':' + roundId;
  const [pending, setPending] = useState<GuessRequest | null>(() => readPending(storageKey, roundId));
  const [players, setPlayers] = useState<PlayerOption[]>([]);
  const [query, setQuery] = useState('');
  const [selected, setSelected] = useState<PlayerOption | null>(null);
  const [open, setOpen] = useState(false);
  const [highlight, setHighlight] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [catalogError, setCatalogError] = useState(false);
  const [loadVersion, setLoadVersion] = useState(0);
  const [result, setResult] = useState<GuessResponse | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    setCatalogError(false);
    setPlayers([]);
    getPlayers(controller.signal, playerCatalogId).then(setPlayers).catch(() => {
      if (!controller.signal.aborted) setCatalogError(true);
    });
    return () => controller.abort();
  }, [loadVersion, playerCatalogId]);

  const correct = Boolean(progress?.answeredCorrectly || result?.correct);
  const points = progress?.points || result?.points || 0;
  const attemptsUsed = Math.max(progress?.attemptsUsed ?? 0, result?.attemptsUsed ?? 0);
  const attemptsRemaining = Math.max(0, 3 - attemptsUsed);
  const matches = useMemo(() => findPlayerMatches(players, query), [players, query]);
  const locked = !active || correct || attemptsRemaining === 0;

  function remember(value: GuessRequest | null) {
    setPending(value);
    try {
      if (value) sessionStorage.setItem(storageKey, JSON.stringify(value));
      else sessionStorage.removeItem(storageKey);
    } catch {
      // Submission still works if browser storage is disabled.
    }
  }

  function choose(player: PlayerOption) {
    setSelected(player);
    setQuery(playerLabel(player));
    setOpen(false);
    setError('');
  }

  function keyboard(event: KeyboardEvent<HTMLInputElement>) {
    if (event.key === 'ArrowDown') {
      event.preventDefault();
      setOpen(true);
      setHighlight(value => Math.min(value + 1, matches.length - 1));
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      setHighlight(value => Math.max(0, value - 1));
    } else if (event.key === 'Enter' && open) {
      event.preventDefault();
      if (matches[highlight]) choose(matches[highlight]);
    } else if (event.key === 'Escape') {
      setOpen(false);
    }
  }

  async function send(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy || (!pending && (locked || !selected))) return;
    const guess = pending ?? { roundId, requestId: requestId(), playerId: selected!.id };
    remember(guess);
    setBusy(true);
    setOpen(false);
    setError('');
    try {
      const response = await submitGuess(session, guess);
      setResult(response);
      remember(null);
      setSelected(null);
      setQuery('');
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'Could not submit your guess.');
      // A definite rejection resolves the request. Network/5xx failures keep its retry ID.
      if (failure instanceof ApiError && failure.status < 500 && failure.status !== 408) remember(null);
    } finally {
      await refresh();
      setBusy(false);
    }
  }

  const guessDots = (
    <div className="guess-dots" aria-label={`${attemptsRemaining} ${attemptsRemaining === 1 ? 'guess' : 'guesses'} left`}>
      {[0, 1, 2].map(index => {
        const isCorrectDot = correct && index === attemptsUsed - 1;
        const isWrongDot = index < attemptsUsed && !isCorrectDot;
        const cls = isCorrectDot ? 'is-correct' : isWrongDot ? 'is-wrong' : 'is-remaining';
        return <ResultIndicator key={index} className="guess-dot" state={cls}
          label={`Attempt ${index + 1}: ${isCorrectDot ? 'correct' : isWrongDot ? 'wrong' : 'remaining'}`} />;
      })}
    </div>
  );

  return (
    <form className="guess-form" onSubmit={send}>
      {(correct || attemptsRemaining === 0 || !active || (result && !result.correct)) && (
        <div className="guess-status" aria-live="polite">
          {correct ? <p className="guess-success">Correct! +{points} points.</p> :
           attemptsRemaining === 0 ? <p>No guesses left.</p> :
           !active ? <p>Round ended.</p> :
           result && !result.correct && <p>Not quite. Try again.</p>}
          {locked && guessDots}
        </div>
      )}
      {pending ? (
        <div className="pending-guess">
          <p>Your last submission is unconfirmed. Retry to recover its result.</p>
          <button className="button primary" disabled={busy}>{busy ? 'Checking…' : 'Retry guess'}</button>
        </div>
      ) : !locked && (
        <>
          <label htmlFor="guess-player">Your answer</label>
          <div className="autocomplete">
            <input id="guess-player" role="combobox" aria-autocomplete="list"
              aria-controls="player-options" aria-expanded={open && matches.length > 0}
              aria-activedescendant={open && matches[highlight] ? 'player-option-' + matches[highlight].id : undefined}
              placeholder="Search players…" value={query} autoComplete="off"
              disabled={busy || catalogError} onFocus={() => setOpen(true)}
              onBlur={() => setOpen(false)} onKeyDown={keyboard}
              onChange={event => {
                setQuery(event.target.value);
                setSelected(null);
                setHighlight(0);
                setOpen(true);
              }} />
            {open && !busy && (
              <ul className="player-options" id="player-options" role="listbox" aria-label="Matching players">
                {matches.map((player, index) => (
                  <li key={player.id} id={'player-option-' + player.id} role="option"
                    aria-selected={index === highlight}
                    onMouseDown={event => event.preventDefault()} onClick={() => choose(player)}>
                    {playerLabel(player)}
                  </li>
                ))}
                {matches.length === 0 && <li role="presentation">No matching players.</li>}
              </ul>
            )}
          </div>
          {guessDots}
          {catalogError ? (
            <div role="alert"><p>Could not load the player list.</p>
              <button className="button secondary" type="button" onClick={() => setLoadVersion(value => value + 1)}>Reload players</button>
            </div>
          ) : <button className="button primary" disabled={busy || !selected}>
            {busy ? 'Submitting…' : 'Submit guess'}
          </button>}
        </>
      )}
      {error && <p className="error" role="alert">{error}</p>}
    </form>
  );
}
