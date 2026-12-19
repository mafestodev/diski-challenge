import assert from 'node:assert/strict';
import test from 'node:test';
import { rankPlayers } from '../src/shared/leaderboard.ts';

const player = (nickname, score) => ({ id: nickname, nickname, score, roundPoints: 0 });

test('final positions use total points without changing the original roster', () => {
  const roster = [player('Lebo', 300), player('Thabo', 700), player('Ada', 100)];
  assert.deepEqual(rankPlayers(roster).map(value => [value.nickname, value.rank]), [
    ['Thabo', 1], ['Lebo', 2], ['Ada', 3],
  ]);
  assert.equal(roster[0].nickname, 'Lebo');
});

test('equal scores share a position and leave the next position open', () => {
  assert.deepEqual(rankPlayers([
    player('Thabo', 500), player('Lebo', 500), player('Ada', 300),
  ]).map(value => value.rank), [1, 1, 3]);
});

test('all-zero scores remain tied and an empty roster is safe', () => {
  assert.deepEqual(rankPlayers([player('Thabo', 0), player('Lebo', 0)])
    .map(value => value.rank), [1, 1]);
  assert.deepEqual(rankPlayers([]), []);
});
