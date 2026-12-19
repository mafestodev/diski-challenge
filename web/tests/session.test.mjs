import test from 'node:test';
import assert from 'node:assert/strict';
import { canControlGame, canSubmitGuess, managementToken, readSession, saveSession } from '../src/shared/session.ts';

const solo = { roomId: 'room', code: 'ABC123', token: 'player-token', hostToken: 'host-token', playerId: 'player', role: 'solo' };

test('solo uses the player identity for guessing and the owner identity for controls', () => {
  assert.equal(canControlGame(solo), true);
  assert.equal(canSubmitGuess(solo), true);
  assert.equal(managementToken(solo), 'host-token');
  assert.equal(solo.token, 'player-token');
  assert.equal(canControlGame({ ...solo, role: 'player' }), false);
  assert.equal(canSubmitGuess({ ...solo, role: 'host' }), false);
  assert.equal(managementToken({ ...solo, role: 'host', token: 'host' }), 'host');
  assert.throws(() => managementToken({ ...solo, hostToken: undefined }));
});

test('solo session reload retains both credentials and rejects incomplete sessions', () => {
  const storage = new Map();
  globalThis.sessionStorage = { getItem: key => storage.get(key) ?? null, setItem: (key, value) => storage.set(key, value), removeItem: key => storage.delete(key) };
  saveSession(solo);
  assert.deepEqual(readSession(''), solo);
  assert.equal(readSession('OTHER1'), null);
  saveSession({ ...solo, hostToken: undefined });
  assert.equal(readSession(''), null);
  saveSession(null);
  assert.equal(readSession(''), null);
  delete globalThis.sessionStorage;
});
