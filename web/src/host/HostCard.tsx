import { useState } from 'react';
import { RoundCountPicker } from '../shared/RoundCountPicker';
import { createRoom } from '../shared/api';
import type { Session } from '../shared/types';

export function HostCard({ onHost }: { onHost: (session: Session) => void }) {
  const [roundCount, setRoundCount] = useState(5);
  const [roundDurationSeconds, setRoundDurationSeconds] = useState(120);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function host() {
    setBusy(true);
    setError('');
    try {
      const room = await createRoom(roundCount, roundDurationSeconds);
      onHost({ roomId: room.roomId, code: room.code, token: room.hostToken, role: 'host' });
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'Could not create a room.');
    } finally {
      setBusy(false);
    }
  }
  return (
    <section className="card host-card" aria-labelledby="host-title">
      <h2 id="host-title">Host a game</h2>
      <p>Create a room and invite your friends.</p>
      <RoundCountPicker value={roundCount} onChange={setRoundCount}
        durationSeconds={roundDurationSeconds} onDurationChange={setRoundDurationSeconds} disabled={busy} />
      <button className="button primary" disabled={busy} onClick={host}>
        {busy ? 'Creating…' : 'Create room'}
      </button>
      {error && <p className="error" role="alert">{error}</p>}
    </section>
  );
}
