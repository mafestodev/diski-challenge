import { managementToken } from './session';
import type { CreatedRoom, GuessRequest, GuessResponse, JoinedRoom, Lobby, PlayerOption, Session } from './types';

export class ApiError extends Error {
  constructor(public status: number, message: string) {
    super(message);
  }
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  let response: Response;
  try {
    response = await fetch(path, options);
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') throw error;
    throw new Error('Cannot reach the API. Check that it is running, then try again.');
  }
  if (!response.ok) {
    const problem = await response.json().catch(() => ({}));
    const message = problem.detail ??
      (response.status === 400 ? 'Check the room code and nickname.' :
       response.status === 404 ? 'Room not found, expired, or unavailable to this session.' :
       response.status === 401 ? 'Your room session is invalid. Join the room again.' :
       'The server could not complete that request. Try again.');
    throw new ApiError(response.status, message);
  }
  return response.json();
}

export const getGameOptions = (signal: AbortSignal) => request<{
  defaultRounds: number;
  minimumRounds: number;
  maximumRounds: number;
  defaultRoundDurationSeconds: number;
  minimumRoundDurationSeconds: number;
  maximumRoundDurationSeconds: number;
}>('/api/game-options', { signal });

export const createRoom = (roundCount = 5, roundDurationSeconds = 120) =>
  request<CreatedRoom>('/api/rooms', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ roundCount, roundDurationSeconds }),
  });

export const joinRoom = (code: string, nickname: string) =>
  request<JoinedRoom>('/api/rooms/' + encodeURIComponent(code) + '/join', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ nickname }),
  });

export const getLobby = (session: Session, signal: AbortSignal) =>
  request<Lobby>('/api/rooms/' + encodeURIComponent(session.code), {
    headers: { Authorization: 'Bearer ' + session.token },
    signal,
  });


export const startGame = (session: Session) =>
  request<Lobby>('/api/rooms/' + encodeURIComponent(session.code) + '/start', {
    method: 'POST',
    headers: { Authorization: 'Bearer ' + managementToken(session) },
  });

export const nextRound = (session: Session, roundId: string) =>
  request<Lobby>('/api/rooms/' + encodeURIComponent(session.code) + '/rounds/next', {
    method: 'POST',
    headers: {
      Authorization: 'Bearer ' + managementToken(session),
      'Content-Type': 'application/json',
    },
    body: JSON.stringify({ roundId }),
  });


export const getPlayers = (signal: AbortSignal, catalog: string) =>
  request<PlayerOption[]>('/api/players?catalog=' + encodeURIComponent(catalog), { signal });

export const submitGuess = (session: Session, guess: GuessRequest) =>
  request<GuessResponse>('/api/rooms/' + encodeURIComponent(session.code) + '/guesses', {
    method: 'POST',
    headers: {
      Authorization: 'Bearer ' + session.token,
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(guess),
  });


export const replayGame = (session: Session, finishedRoundId: string, roundCount?: number, roundDurationSeconds?: number) =>
  request<Lobby>('/api/rooms/' + encodeURIComponent(session.code) + '/replay', {
    method: 'POST',
    headers: {
      Authorization: 'Bearer ' + managementToken(session),
      'Content-Type': 'application/json',
    },
    body: JSON.stringify({ finishedRoundId, roundCount, roundDurationSeconds }),
  });

export const startSoloGame = (roundCount = 5, roundDurationSeconds = 120) => request<{
  roomId: string; code: string; hostToken: string; playerToken: string; playerId: string; lobby: Lobby;
}>('/api/solo-games', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({ roundCount, roundDurationSeconds }),
});
