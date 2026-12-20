import { useState } from 'react';
import { startSoloGame } from '../shared/api';
import { RoundCountPicker } from '../shared/RoundCountPicker';
import type { Session } from '../shared/types';

export function SoloSetup({ onStart }: { onStart: (session: Session) => void }) {
  const [roundCount, setRoundCount] = useState(5);
  const [roundDurationSeconds, setRoundDurationSeconds] = useState(120);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function start() {
    setBusy(true);
    setError('');
    try {
      const game = await startSoloGame(roundCount, roundDurationSeconds);
      onStart({ roomId: game.roomId, code: game.code, token: game.playerToken,
        hostToken: game.hostToken, playerId: game.playerId, role: 'solo' });
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'Could not start your game.');
    } finally {
      setBusy(false);
    }
  }
  return <section className="card solo-setup" aria-labelledby="solo-title">
    <h2 id="solo-title">Single player</h2>
    <RoundCountPicker value={roundCount} onChange={setRoundCount}
      durationSeconds={roundDurationSeconds} onDurationChange={setRoundDurationSeconds} disabled={busy} />
    <button className="button primary" onClick={start} disabled={busy}>{busy ? 'Starting…' : 'Start game'}</button>
    {error && <p className="error" role="alert">{error}</p>}
  </section>;
}
