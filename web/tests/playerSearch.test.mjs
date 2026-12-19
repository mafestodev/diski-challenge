import test from 'node:test';
import assert from 'node:assert/strict';
import { findPlayerMatches, playerLabel } from '../src/player/playerSearch.ts';

test('search ignores accents and letter case, retaining the dataset ID', () => {
  const player = { id: 28003, name: 'Lionel Messi', displayName: 'Lionel Messi' };
  const odegaard = { id: 316264, name: 'Martin Ødegaard' };
  assert.equal(findPlayerMatches([player, odegaard], 'MESSI')[0].id, 28003);
  assert.equal(findPlayerMatches([player, odegaard], 'odegaard')[0].id, 316264);
  assert.equal(findPlayerMatches([{ id: 1, name: 'Ángel Di María' }], 'di maria')[0].id, 1);
});

test('duplicate names keep distinct labels and can be searched by context', () => {
  const players = [
    { id: 1, name: 'Paulinho', displayName: 'Paulinho · Brazil · 1988 · #1' },
    { id: 2, name: 'Paulinho', displayName: 'Paulinho · Portugal · 1992 · #2' },
  ];
  assert.equal(findPlayerMatches(players, 'paulinho').length, 2);
  assert.notEqual(playerLabel(players[0]), playerLabel(players[1]));
  assert.equal(findPlayerMatches(players, 'portugal')[0].id, 2);
});

test('exact names appear before partial names and results stay bounded', () => {
  const players = [{ id: 1, name: 'Lionel Messi' }, { id: 2, name: 'Messi' }, { id: 3, name: 'Messias' }];
  assert.equal(findPlayerMatches(players, 'messi')[0].id, 2);
  assert.equal(findPlayerMatches(players, '', 2).length, 2);
  assert.deepEqual(findPlayerMatches(players, 'missing'), []);
  assert.equal(playerLabel(players[0]), 'Lionel Messi');
});
