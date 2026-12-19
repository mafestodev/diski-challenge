import type { Session } from './types';

const key = 'diski-lobby-session';

export function readSession(invite: string): Session | null {
  try {
    const value = JSON.parse(sessionStorage.getItem(key) ?? 'null');
    if (!value || typeof value.roomId !== 'string' ||
        typeof value.code !== 'string' || typeof value.token !== 'string' ||
        !['host', 'player', 'solo'].includes(value.role) ||
        (value.role === 'solo' && (typeof value.hostToken !== 'string' || !value.hostToken || typeof value.playerId !== 'string')) ||
        (invite && invite !== value.code)) return null;
    return value as Session;
  } catch {
    return null;
  }
}

export function saveSession(session: Session | null) {
  try {
    if (session) sessionStorage.setItem(key, JSON.stringify(session));
    else sessionStorage.removeItem(key);
  } catch {
    // The current view still works when browser storage is unavailable.
  }
}

export function canControlGame(session: Session): boolean {
  return session.role === 'host' || session.role === 'solo';
}

export function canSubmitGuess(session: Session): boolean {
  return session.role === 'player' || session.role === 'solo';
}

export function managementToken(session: Session): string {
  if (session.role !== 'solo') return session.token;
  if (!session.hostToken) throw new Error('Your game session is incomplete. Start a new game.');
  return session.hostToken;
}
