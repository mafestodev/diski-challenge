export type LobbyPlayer = { id: string; nickname: string; score: number; roundPoints: number };
export type Lobby = {
  roomId: string;
  code: string;
  expiresAt: string;
  players: LobbyPlayer[];
  serverNow: string;
  game: GameView | null;
  roundCount: number;
  roundDurationSeconds: number;
  isSinglePlayer: boolean;
};
export type CreatedRoom = {
  roomId: string;
  code: string;
  joinPath: string;
  hostToken: string;
  expiresAt: string;
  roundCount?: number;
  roundDurationSeconds?: number;
};
export type JoinedRoom = { playerId: string; playerToken: string; lobby: Lobby };
export type Session = {
  roomId: string;
  code: string;
  token: string;
  role: 'host' | 'player' | 'solo';
  hostToken?: string;
  playerId?: string;
};


export type GameView = {
  status: 'Playing' | 'BetweenRounds' | 'Finished';
  totalRounds: number;
  gameNumber: number;
  playerCatalogId: string;
  myProgress: PlayerRoundProgress | null;
  myRoundResults?: { number: number; correct: boolean }[] | null;
  round: {
    id: string;
    number: number;
    startsAt: string;
    endsAt: string;
    clues: { player: string; club: string }[];
    answer: string | null;
  };
};
export type ServerClock = { serverMs: number; monotonicMs: number };


export type PlayerOption = { id: number; name: string; displayName?: string | null };
export type PlayerRoundProgress = {
  attemptsUsed: number;
  attemptsRemaining: number;
  answeredCorrectly: boolean;
  points: number;
};
export type GuessRequest = { roundId: string; requestId: string; playerId: number };
export type GuessResponse = { correct: boolean; points: number; attemptsUsed: number; attemptsRemaining: number };
