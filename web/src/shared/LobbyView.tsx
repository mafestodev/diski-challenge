import { useEffect, useState } from 'react';
import { canControlGame } from './session';
import { QRCodeCanvas } from 'qrcode.react';
import { useLobby } from './useLobby';
import { startGame, nextRound, replayGame } from './api';
import { RoundPanel } from './RoundPanel';
import { ResultsScreen } from './ResultsScreen';
import { roundIndicator } from './roundIndicators';
import { ResultIndicator } from './ResultIndicator';
import type { Session } from './types';

export function LobbyView({ session, onExit }: { session: Session; onExit: () => void }) {
  const { lobby, status, error, clock, refresh } = useLobby(session);
  const [starting, setStarting] = useState(false);
  const [rosterOpen, setRosterOpen] = useState(() => window.matchMedia('(min-width: 851px)').matches);
  useEffect(() => {
    const media = window.matchMedia('(min-width: 851px)');
    const resize = () => setRosterOpen(media.matches);
    media.addEventListener('change', resize);
    return () => media.removeEventListener('change', resize);
  }, []);
  const [commandError, setCommandError] = useState('');
  const [copied, setCopied] = useState(false);
  const [copyError, setCopyError] = useState('');
  const [confirmExit, setConfirmExit] = useState(false);
  const joinUrl = new URL('/?room=' + session.code, window.location.origin).href;
  const me = lobby?.players.find(player => player.id === session.playerId);
  async function copyLink() {
    try {
      await navigator.clipboard.writeText(joinUrl);
      setCopied(true);
    } catch {
      setCopyError('Copy the invite address shown below.');
    }
  }

  async function begin() {
    setStarting(true);
    setCommandError('');
    try {
      if (lobby?.game) await nextRound(session, lobby.game.round.id);
      else await startGame(session);
      await refresh();
    } catch (failure) {
      setCommandError(failure instanceof Error ? failure.message : 'Could not start the round.');
      await refresh();
    } finally {
      setStarting(false);
    }
  }

  async function replay(roundCount: number, roundDurationSeconds: number) {
    if (lobby?.game?.status !== 'Finished') return;
    setStarting(true);
    setCommandError('');
    try {
      await replayGame(session, lobby.game.round.id, roundCount, roundDurationSeconds);
      await refresh();
    } catch (failure) {
      setCommandError(failure instanceof Error ? failure.message : 'Could not start a new game.');
      await refresh();
    } finally {
      setStarting(false);
    }
  }

  const game = lobby?.game;
  const masthead = (
    <header className="masthead">
      <span className="brand">DISKI<span>CHALLENGE</span></span>
      {game && (
        <div className="masthead-status">
          <div className="round-dots" aria-label={`Round ${game.round.number} of ${game.totalRounds}`}>
            {game.totalRounds <= 12 ? (
              Array.from({ length: game.totalRounds }, (_, index) => {
                const step = index + 1;
                const indicator = roundIndicator(game, step);
                return <ResultIndicator key={step} className="round-dot" state={indicator.className} label={indicator.label} />;
              })
            ) : (
              <span className="round-fraction">Round {game.round.number}/{game.totalRounds}</span>
            )}
          </div>
          {me && (
            <div className="masthead-score" aria-label={`Score: ${me.score} points`}>
              <strong>{me.score}</strong><span>pts</span>
            </div>
          )}
        </div>
      )}
      <div className="masthead-actions">
        <button type="button" className="leave-button" onClick={() => setConfirmExit(value => !value)}>
          Leave game
        </button>
        {confirmExit && (
          <div className="leave-confirm" role="dialog" aria-label="Leave game confirmation">
            <span>Are you sure?</span>
            <button type="button" className="button primary leave-confirm-yes" onClick={onExit}>Leave</button>
            <button type="button" className="text-button" onClick={() => setConfirmExit(false)}>Stay</button>
          </div>
        )}
      </div>
    </header>
  );

  if (lobby?.game?.status === 'Finished') {
    return <>
      {masthead}
      <main>
        <div className={"lobby-layout" + (session.role === 'solo' ? " solo-layout" : "")}>
          <ResultsScreen game={lobby.game} players={lobby.players} session={session}
            status={status} busy={starting} error={commandError} onReplay={replay}
            roundCount={lobby.roundCount} roundDurationSeconds={lobby.roundDurationSeconds} />
          {error && <p className="error connection-error" role="alert">{error}</p>}
        </div>
      </main>
    </>;
  }

  return (
    <>
      {masthead}
      <main>
        <div className={"lobby-layout" + (session.role === 'solo' ? " solo-layout" : "")}>
          {lobby?.game ? <RoundPanel
            key={lobby.game.round.id} game={lobby.game} clock={clock} session={session}
            status={status} busy={starting} commandError={commandError}
            onNext={begin} refresh={refresh}
          /> : <section className="card invite-card" aria-labelledby="lobby-title">
        <div className="card-topline">
          <p className="eyebrow">{session.role === 'host' ? 'Hosting' : 'Joined'}</p>
          <span className={'connection ' + (status === 'Live' ? 'is-live' : '')} role="status">{status}</span>
        </div>
        <h1 id="lobby-title">{session.role === 'host' ? 'Lobby' : 'Welcome' + (me ? ', ' + me.nickname : '')}</h1>
        <p className="muted">{session.role === 'host'
          ? 'Share the code or invite link.'
          : 'Waiting for the host.'}</p>
        <p className="room-label">Room code</p>
        <strong className="room-code">{session.code}</strong>
        {session.role === 'host' && (
          <div className="invite-options">
            <div className="qr-frame"><QRCodeCanvas value={joinUrl} size={128} marginSize={2} title="Scan to join this room" /></div>
            <div className="invite-link">
              <button className="button primary" onClick={copyLink}>{copied ? 'Link copied' : 'Copy invite link'}</button>
              <a href={joinUrl} target="_blank" rel="noopener noreferrer">{joinUrl}</a>
              {copyError && <p role="status">{copyError}</p>}
            </div>
          </div>
        )}
        {canControlGame(session) && <div className="start-controls">
          <button className="button primary" disabled={starting || !lobby?.players.length || status === 'Unavailable'}
            onClick={begin}>{starting ? 'Starting…' : 'Start game'}</button>
          <p className="fine-print">{lobby?.players.length
            ? `${lobby.roundCount} ${lobby.roundCount === 1 ? 'round' : 'rounds'} · ${lobby.roundDurationSeconds} seconds each`
            : 'Waiting for a player to join.'}</p>
        </div>}
        {commandError && <p className="error" role="alert">{commandError}</p>}
      </section>}
      {error && <p className="error connection-error" role="alert">{error}</p>}
      {session.role !== 'solo' && <section className={"card roster-card" + (rosterOpen ? " is-expanded" : "")} aria-labelledby="roster-title">
        <div className="roster-heading"><h2 id="roster-title">{lobby?.game ? 'Scoreboard' : 'Players'}</h2>
          <span className="player-count">{lobby ? lobby.players.length : '…'} / 20</span>
          <button type="button" className="roster-toggle" aria-controls="roster-content" aria-expanded={rosterOpen}
            onClick={() => setRosterOpen(value => !value)}>{rosterOpen ? 'Hide' : 'Show'}</button>
        </div>
        <div id="roster-content" className="roster-content" hidden={!rosterOpen}>
        {lobby?.players.length ? (
          <ul className="roster" aria-label="Players in the room">
            {lobby.players.map(player => (
              <li key={player.id}>
                <span className="avatar" aria-hidden="true">{Array.from(player.nickname)[0]?.toUpperCase()}</span>
                <span className="nickname">{player.nickname}</span>
                {player.id === session.playerId && <span className="you">You</span>}
                {lobby?.game && <span className="player-score">
                  <strong>{player.score}</strong><span>pts</span>
                  {lobby.game.status !== 'Playing' && <small>+{player.roundPoints} this round</small>}
                </span>}
              </li>
            ))}
          </ul>
        ) : (
          <div className="empty-roster">
            <h3>{lobby ? 'Waiting for players' : 'Loading players…'}</h3>
          </div>
        )}
        {lobby?.game?.status === 'Playing' && <p className="score-note">Scores update when the round ends.</p>}
        <p className="sr-only" aria-live="polite">
          {lobby && lobby.players.length + (lobby.players.length === 1 ? ' player has joined.' : ' players have joined.')}
        </p>
        </div>
      </section>}
        </div>
      </main>
    </>
  );
}
