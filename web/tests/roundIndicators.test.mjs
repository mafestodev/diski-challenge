import test from 'node:test';
import assert from 'node:assert/strict';
import { roundIndicator } from '../src/shared/roundIndicators.ts';

const game = { status: 'Playing', gameNumber: 1, totalRounds: 5, round: { number: 3 },
  myRoundResults: [{ number: 1, correct: true }, { number: 2, correct: false }] };

test('saved personal round outcomes select green and red after a refresh', () => {
  const restored = JSON.parse(JSON.stringify(game));
  assert.equal(roundIndicator(restored, 1).className, 'is-correct');
  assert.equal(roundIndicator(restored, 2).className, 'is-wrong');
  assert.match(roundIndicator(restored, 2).label, /no correct answer/);
});

test('a wrong guess in an unfinished round does not mark the round as failed', () => {
  assert.equal(roundIndicator({ ...game, myProgress: { attemptsUsed: 1, answeredCorrectly: false } }, 3).className, 'is-current');
  assert.equal(roundIndicator(game, 4).className, '');
});

test('hosts without personal results keep completed rounds neutral', () => {
  assert.equal(roundIndicator({ ...game, myRoundResults: null }, 1).className, 'is-done');
});

test('the final round can show its result and a replay resets the indicators', () => {
  const finished = { ...game, status: 'Finished', round: { number: 5 }, myRoundResults: [{ number: 5, correct: true }] };
  assert.equal(roundIndicator(finished, 5).className, 'is-correct');
  const replay = { ...game, gameNumber: 2, round: { number: 1 }, myRoundResults: [] };
  assert.equal(roundIndicator(replay, 1).className, 'is-current');
  assert.equal(roundIndicator(replay, 2).className, '');
});
