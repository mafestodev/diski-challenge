import { useState } from 'react';
import { HostCard } from './host/HostCard';
import { JoinForm } from './player/JoinForm';
import { SoloSetup } from './solo/SoloSetup';
import { LobbyView } from './shared/LobbyView';
import { readSession, saveSession } from './shared/session';
import type { Session } from './shared/types';

const invite = new URLSearchParams(window.location.search).get('room')?.trim().toUpperCase() ?? '';

export default function App() {
  const [session, setSession] = useState<Session | null>(() => readSession(invite));
  const [page, setPage] = useState<'solo' | 'multiplayer' | null>(invite ? 'multiplayer' : null);
  const [entryMode, setEntryMode] = useState<'host' | 'join'>(invite ? 'join' : 'host');
  function enter(value: Session) {
    saveSession(value);
    setSession(value);
    window.history.replaceState(null, '', (value.role === 'solo' ? '/?solo=' : '/?room=') + value.code);
  }
  function exit() {
    saveSession(null);
    setSession(null);
    setPage(null);
    window.history.replaceState(null, '', '/');
  }
  return <div className="app-shell">
    <header className="masthead"><span className="brand">DISKI<span>CHALLENGE</span></span></header>
    <main>
      {session ? <LobbyView key={session.token} session={session} onExit={exit} /> : <>
        <div className="intro">
          {page && <button className="text-button back-to-modes" onClick={() => setPage(null)}>Return to Game modes</button>}
          <h1>{page === 'multiplayer' ? 'Multiplayer' : page === 'solo' ? 'Play solo' : <>Know your <em>football?</em></>}</h1>
          {!page && <p>Guess the player from four teammates.</p>}
        </div>
        {!page ? <div className="mode-options">
          <button className="mode-option" onClick={() => setPage('solo')}>
            <span className="mode-icon" aria-hidden="true"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7"><circle cx="12" cy="7" r="4" /><path d="M4 22v-3a8 8 0 0 1 16 0v3" /></svg></span>
            <span className="mode-title">Single player</span><span className="mode-description">Beat the clock.</span>
          </button>
          <button className="mode-option" onClick={() => setPage('multiplayer')}>
            <span className="mode-icon" aria-hidden="true"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7"><circle cx="9" cy="7" r="3.5" /><path d="M2 22v-4a7 7 0 0 1 14 0v4M16 3a4 4 0 0 1 0 8M19 14a6 6 0 0 1 3 5v3" /></svg></span>
            <span className="mode-title">Multiplayer</span><span className="mode-description">Compete with friends.</span>
          </button>
        </div> : page === 'solo' ? <SoloSetup onStart={enter} /> : <>
          <div className="entry-tabs" role="group" aria-label="Choose how to play">
            <button type="button" aria-pressed={entryMode === 'host'} onClick={() => setEntryMode('host')}>Host a game</button>
            <button type="button" aria-pressed={entryMode === 'join'} onClick={() => setEntryMode('join')}>Join a game</button>
          </div>
          <div className="entry-layout" data-mode={entryMode}><HostCard onHost={enter} /><JoinForm invite={invite} onJoin={enter} /></div>
        </>}
      </>}
    </main>
  </div>;
}
