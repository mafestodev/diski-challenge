import type { LobbyPlayer } from './types';

export type RankedPlayer = LobbyPlayer & { rank: number };

export function rankPlayers(players: LobbyPlayer[]): RankedPlayer[] {
  const ordered = [...players].sort((left, right) =>
    right.score - left.score || left.nickname.localeCompare(right.nickname));
  let rank = 0;
  return ordered.map((player, index) => {
    if (index === 0 || player.score !== ordered[index - 1].score) rank = index + 1;
    return { ...player, rank };
  });
}
