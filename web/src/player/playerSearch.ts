import type { PlayerOption } from '../shared/types.ts';

export function playerLabel(player: PlayerOption): string {
  return player.displayName ?? player.name;
}

function normalize(value: string): string {
  const transliterations: Record<string, string> = { ø: 'o', ł: 'l', đ: 'd', ð: 'd', þ: 'th', æ: 'ae', œ: 'oe', ß: 'ss' };
  return value.normalize('NFKD').replace(/\p{M}/gu, '').toLowerCase()
    .replace(/[øłđðþæœß]/g, letter => transliterations[letter]).trim();
}

export function findPlayerMatches(players: PlayerOption[], query: string, limit = 8): PlayerOption[] {
  const search = normalize(query);
  const score = (player: PlayerOption) => {
    const name = normalize(player.name);
    return name === search ? 0 : name.startsWith(search) ? 1 : 2;
  };
  return players.filter(player => normalize(playerLabel(player)).includes(search))
    .sort((a, b) => score(a) - score(b) || playerLabel(a).localeCompare(playerLabel(b)) || a.id - b.id)
    .slice(0, limit);
}
