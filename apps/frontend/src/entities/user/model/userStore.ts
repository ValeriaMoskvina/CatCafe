import { create } from 'zustand';
import { User, AuthResponse } from './types';

interface UserState {
  currentUser: User | null;
  token: string | null;
  refreshToken: string | null;
  isAuthenticated: boolean;
  setSession: (response: AuthResponse) => void;
  setCurrentUser: (user: User) => void;
  setTokens: (accessToken: string, refreshToken?: string) => void;
  logout: () => void;
  initSessionFromStorage: () => void;
}

const getInitialSession = () => {
  const token = localStorage.getItem('jwt_token');
  const refreshToken = localStorage.getItem('refresh_token');
  const userId = localStorage.getItem('user_id');
  const username = localStorage.getItem('user_name');

  if (token && userId && username) {
    return {
      token,
      refreshToken,
      currentUser: { id: userId, username },
      isAuthenticated: true,
    };
  }

  return {
    token: null,
    refreshToken: null,
    currentUser: null,
    isAuthenticated: false,
  };
};

const initialSession = getInitialSession();

export const useUserStore = create<UserState>((set) => ({
  currentUser: initialSession.currentUser,
  token: initialSession.token,
  refreshToken: initialSession.refreshToken,
  isAuthenticated: initialSession.isAuthenticated,

  setSession: (response: AuthResponse) => {
    localStorage.setItem('jwt_token', response.token);
    localStorage.setItem('user_id', response.userId);
    localStorage.setItem('user_name', response.username);
    if (response.refreshToken) {
      localStorage.setItem('refresh_token', response.refreshToken);
    }
    if (response.email) {
      localStorage.setItem('user_email', response.email);
    }

    set({
      token: response.token,
      refreshToken: response.refreshToken || localStorage.getItem('refresh_token'),
      currentUser: { id: response.userId, username: response.username, email: response.email },
      isAuthenticated: true,
    });
  },

  setCurrentUser: (user: User) => {
    localStorage.setItem('user_id', user.id);
    localStorage.setItem('user_name', user.username);
    if (user.email) {
      localStorage.setItem('user_email', user.email);
    }

    set({ currentUser: user });
  },

  setTokens: (accessToken: string, refreshToken?: string) => {
    localStorage.setItem('jwt_token', accessToken);
    if (refreshToken) {
      localStorage.setItem('refresh_token', refreshToken);
    }

    set((state) => ({
      token: accessToken,
      refreshToken: refreshToken || state.refreshToken,
      isAuthenticated: true,
    }));
  },

  logout: () => {
    localStorage.removeItem('jwt_token');
    localStorage.removeItem('refresh_token');
    localStorage.removeItem('user_id');
    localStorage.removeItem('user_name');
    localStorage.removeItem('user_email');

    set({
      token: null,
      refreshToken: null,
      currentUser: null,
      isAuthenticated: false,
    });
  },

  initSessionFromStorage: () => {
    const session = getInitialSession();
    set(session);
  },
}));

if (typeof window !== 'undefined') {
  window.addEventListener('auth:refreshed', ((e: CustomEvent<AuthResponse>) => {
    if (e.detail) {
      useUserStore.getState().setSession(e.detail);
    }
  }) as EventListener);

  window.addEventListener('auth:expired', () => {
    useUserStore.getState().logout();
  });
}

