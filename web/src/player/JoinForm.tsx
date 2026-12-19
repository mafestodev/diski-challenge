import { useState, type FormEvent } from 'react';
import { joinRoom } from '../shared/api';
import type { Session } from '../shared/types';

export function JoinForm({ invite, onJoin }: { invite: string; onJoin: (session: Session) => void }) {
  const [code, setCode] = useState(invite);
  const [nickname, setNickname] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true);
    setError('');
    try {
      const result = await joinRoom(code.trim().toUpperCase(), nickname.trim());
      onJoin({
        roomId: result.lobby.roomId, code: result.lobby.code,
        token: result.playerToken, role: 'player', playerId: result.playerId,
      });
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'Could not join the room.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="card join-card" aria-labelledby="join-title">
      <h2 id="join-title">Join a game</h2>
      <form onSubmit={submit}>
        <label htmlFor="room-code">Room code</label>
        <input id="room-code" className="code-input" value={code}
          onChange={event => setCode(event.target.value.toUpperCase().replace(/[^A-Z0-9]/g, ''))}
          placeholder="ABC123" required minLength={6} maxLength={6}
          autoCapitalize="characters" autoComplete="off" spellCheck={false} />
        <label htmlFor="nickname">Your nickname</label>
        <input id="nickname" value={nickname} onChange={event => setNickname(event.target.value)}
          placeholder="Enter your nickname" required maxLength={24} autoComplete="nickname" />
        <button className="button secondary" disabled={busy || !nickname.trim()}>
          {busy ? 'Joining…' : 'Join room'}
        </button>
        {error && <p className="error" role="alert">{error}</p>}
      </form>
    </section>
  );
}
