import * as signalR from '@microsoft/signalr';
import { APP_CONFIG } from '@shared/config';
import { refreshAccessToken, isJwtExpiringSoon } from './httpClient';
import { useCatStore, CatDto, CatMovement, CatAction, CatState } from '@entities/cat';
import { catApi } from '@entities/cat/api/catApi';
import { create } from 'zustand';

export type ConnectionState = 'connected' | 'reconnecting' | 'disconnected';

interface SignalRStoreState {
  connectionState: ConnectionState;
  setConnectionState: (state: ConnectionState) => void;
}

export const useSignalRStore = create<SignalRStoreState>((set) => ({
  connectionState: 'disconnected',
  setConnectionState: (connectionState) => set({ connectionState }),
}));

let hubConnection: signalR.HubConnection | null = null;

export function getSignalRConnection(): signalR.HubConnection {
  if (hubConnection) {
    return hubConnection;
  }

  hubConnection = new signalR.HubConnectionBuilder()
    .withUrl(APP_CONFIG.HUB_URL, {
      accessTokenFactory: async () => {
        let token = localStorage.getItem('jwt_token') || '';
        if (token && isJwtExpiringSoon(token, 60)) {
          const fresh = await refreshAccessToken();
          if (fresh) {
            token = fresh;
          }
        }
        return token;
      },
    })
    .withAutomaticReconnect([0, 2000, 5000, 10000])
    .configureLogging(signalR.LogLevel.Information)
    .build();

  hubConnection.onreconnecting(() => {
    useSignalRStore.getState().setConnectionState('reconnecting');
  });

  hubConnection.onreconnected(async () => {
    useSignalRStore.getState().setConnectionState('connected');
    try {
      await hubConnection?.invoke('JoinCafe');
      const cats = await catApi.getCats();
      useCatStore.getState().setCats(cats);
    } catch (err) {
      console.error('Failed to resync cafe cats on reconnect:', err);
    }
  });

  hubConnection.onclose(() => {
    useSignalRStore.getState().setConnectionState('disconnected');
  });

  hubConnection.on('CatCreated', (cat: CatDto) => {
    useCatStore.getState().upsertCat(cat);
  });

  hubConnection.on(
    'CatMoved',
    (catIdOrMovement: string | (CatMovement & { catId?: string; traceParent?: string }), maybeMovement?: CatMovement) => {
      let movement: (CatMovement & { catId?: string; traceParent?: string }) | undefined;
      let catId: string | undefined;

      if (typeof catIdOrMovement === 'string' && maybeMovement) {
        catId = catIdOrMovement;
        movement = maybeMovement;
      } else if (typeof catIdOrMovement === 'object' && catIdOrMovement.catId) {
        catId = catIdOrMovement.catId;
        movement = catIdOrMovement;
      }

      if (catId && movement) {
        const traceParent = movement.traceParent || (movement as { TraceParent?: string }).TraceParent;
        if (traceParent) {
          console.info(`[SignalR] CatMoved received for cat ${catId} with traceParent: ${traceParent}`);
        }
        useCatStore.getState().updateMovement(catId, movement);
      }
    }
  );

  hubConnection.on(
    'CatActionStarted',
    (catIdOrDto: string | { catId?: string; actorCatId?: string; targetCatId?: string; action?: CatAction }, action?: CatAction) => {
      if (typeof catIdOrDto === 'string' && action) {
        useCatStore.getState().setAction(catIdOrDto, action);
      } else if (typeof catIdOrDto === 'object' && catIdOrDto !== null) {
        const dto = catIdOrDto;
        const actorId = dto.actorCatId || dto.catId;
        const targetId = dto.targetCatId;
        const act = (dto.action || action) as CatAction;

        if (actorId && act) {
          useCatStore.getState().setAction(actorId, act);
        }
        if (targetId && targetId !== '00000000-0000-0000-0000-000000000000' && act) {
          useCatStore.getState().setAction(targetId, act);
        }
      }
    }
  );

  hubConnection.on('CatFed', (catId: string) => {
    useCatStore.getState().addEffect(catId, 'food');
  });

  hubConnection.on('CatPetted', (catId: string) => {
    useCatStore.getState().addEffect(catId, 'hearts');
  });

  hubConnection.on('CatStateUpdated', (catId: string, state: CatState) => {
    useCatStore.getState().updateState(catId, state);
  });

  hubConnection.on('CatDied', (catId: string) => {
    useCatStore.getState().markDied(catId);
  });

  return hubConnection;
}

export async function startSignalR(): Promise<void> {
  const token = localStorage.getItem('jwt_token');
  if (!token) {
    useSignalRStore.getState().setConnectionState('disconnected');
    return;
  }

  const connection = getSignalRConnection();
  if (connection.state === signalR.HubConnectionState.Connected) {
    return;
  }

  try {
    await connection.start();
    try {
      await connection.invoke('JoinCafe');
    } catch (joinErr) {
      console.error('Failed to join cafe room:', joinErr);
    }
    useSignalRStore.getState().setConnectionState('connected');
  } catch (err) {
    console.error('SignalR start failed:', err);
    useSignalRStore.getState().setConnectionState('disconnected');
  }
}

export async function stopSignalR(): Promise<void> {
  if (hubConnection && hubConnection.state !== signalR.HubConnectionState.Disconnected) {
    try {
      await hubConnection.stop();
    } finally {
      useSignalRStore.getState().setConnectionState('disconnected');
    }
  } else {
    useSignalRStore.getState().setConnectionState('disconnected');
  }
}
