import type { GameView } from './types.ts';

export function roundIndicator(game: GameView, number: number): { className: string; label: string } {
  const result = game.myRoundResults?.find(value => value.number === number);
  if (result) return result.correct
    ? { className: 'is-correct', label: `Round ${number}: correct` }
    : { className: 'is-wrong', label: `Round ${number}: no correct answer` };
  if (number < game.round.number || (number === game.round.number && game.status !== 'Playing'))
    return { className: 'is-done', label: `Round ${number}: completed` };
  return number === game.round.number
    ? { className: 'is-current', label: `Round ${number}: in progress` }
    : { className: '', label: `Round ${number}: upcoming` };
}
