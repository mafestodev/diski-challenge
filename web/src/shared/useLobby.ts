import { useCallback, useEffect, useRef, useState } from 'react';
import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { ApiError, getLobby } from './api';
import type { Lobby, ServerClock, Session } from './types';

export type ConnectionStatus = 'Connecting' | 'Live' | 'Reconnecting' | 'Offline' | 'Unavailable';

export function useLobby(session: Session) {
  const [lobby, setLobby] = useState<Lobby | null>(null);
  const [status, setStatus] = useState<ConnectionStatus>('Connecting');
  const [error, setError] = useState('');
  const [clock, setClock] = useState<ServerClock>({ serverMs: Date.now(), monotonicMs: performance.now() });
  const refreshRef = useRef<() => Promise<void>>(async () => {});
  const refreshLobby = useCallback(() => refreshRef.current(), []);

  useEffect(() => {
    const controller = new AbortController();
    let disposed = false;
    let terminal = false;
    let retry: ReturnType<typeof setTimeout> | undefined;
    let delay = 1000;
    let refreshing = false;
    let hasSnapshot = false;
    let refreshAgain = false;
    const connection = new HubConnectionBuilder()
      .withUrl('/hubs/lobby')
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Error)
      .build();

    async function refresh() {
      if (disposed || terminal) return;
      if (refreshing) {
        refreshAgain = true;
        return;
      }
      refreshing = true;
      try {
        do {
          refreshAgain = false;
          const requestStarted = performance.now();
          const snapshot = await getLobby(session, controller.signal);
          const receivedAt = performance.now();
          if (disposed) return;
          hasSnapshot = true;
          setLobby(snapshot);
          setClock({
            serverMs: Date.parse(snapshot.serverNow) + (receivedAt - requestStarted) / 2,
            monotonicMs: receivedAt,
          });
          setError('');
        } while (refreshAgain && !disposed);
      } catch (failure) {
        if (disposed) return;
        setError(failure instanceof Error ? failure.message : 'Could not refresh the lobby.');
        if (failure instanceof ApiError && [401, 404, 410].includes(failure.status)) {
          terminal = true;
          setStatus('Unavailable');
          await connection.stop();
        }
      } finally {
        refreshing = false;
      }
    }

    function retryLater() {
      if (disposed || terminal) return;
      clearTimeout(retry);
      retry = setTimeout(connect, delay);
      delay = Math.min(delay * 2, 10000);
    }

    async function subscribe() {
      await connection.invoke('Subscribe', session.code, session.token);
      if (disposed || terminal) return;
      delay = 1000;
      setStatus('Live');
      await refresh();
    }

    async function connect() {
      if (disposed || terminal || connection.state !== HubConnectionState.Disconnected) return;
      setStatus(hasSnapshot ? 'Reconnecting' : 'Connecting');
      try {
        await connection.start();
        if (disposed) {
          await connection.stop();
          return;
        }
        await subscribe();
      } catch {
        if (disposed || terminal) return;
        setStatus('Offline');
        setError('Live connection interrupted. Retrying automatically.');
        await refresh();
        await connection.stop();
        retryLater();
      }
    }

    const onRoomChanged = (event: { roomId: string }) => {
      if (event.roomId === session.roomId) void refresh();
    };
    connection.on('LobbyChanged', onRoomChanged);
    connection.on('RoundStarted', onRoomChanged);
    connection.on('GuessSubmitted', onRoomChanged);
    refreshRef.current = refresh;
    connection.onreconnecting(() => {
      if (!disposed && !terminal) setStatus('Reconnecting');
    });
    connection.onreconnected(() => {
      void subscribe().catch(async () => {
        if (!disposed && !terminal) {
          await refresh();
          await connection.stop();
          retryLater();
        }
      });
    });
    connection.onclose(() => {
      if (!disposed && !terminal) {
        setStatus('Offline');
        retryLater();
      }
    });
    const onVisible = () => {
      if (!document.hidden) void refresh();
    };
    document.addEventListener('visibilitychange', onVisible);
    const interval = setInterval(() => void refresh(), 15000);
    // Load state even when the live transport is temporarily unavailable.
    void refresh();
    void connect();

    return () => {
      disposed = true;
      refreshRef.current = async () => {};
      controller.abort();
      clearTimeout(retry);
      clearInterval(interval);
      document.removeEventListener('visibilitychange', onVisible);
      void connection.stop();
    };
    // The connection belongs to this tab's current room session.
  }, [session]);

  return { lobby, status, error, clock, refresh: refreshLobby };
}
