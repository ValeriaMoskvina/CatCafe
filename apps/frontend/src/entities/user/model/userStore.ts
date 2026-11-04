import { create } from 'zustand';
import { User, AuthResponse } from './types';

interface UserState {
  currentUser: User | null;
  token: string | null;
  isAuthenticated: boolean;
  setSession: (response: AuthResponse) => void;
  logout: () => void;
  initSessionFromStorage: () => void;
}

export const useUserStore = create<UserState>((set) => ({
  currentUser: null,
  token: localStorage.getItem('jwt_token'),
  isAuthenticated: Boolean(localStorage.getItem('jwt_token')),

  setSession: (response: AuthResponse) => {
    localStorage.setItem('jwt_token', response.token);
    localStorage.setItem('user_id', response.userId);
    localStorage.setItem('user_name', response.username);

    set({
      token: response.token,
      currentUser: { id: response.userId, username: response.username },
      isAuthenticated: true,
    });
  },

  logout: () => {
    localStorage.removeItem('jwt_token');
    localStorage.removeItem('user_id');
    localStorage.removeItem('user_name');

    set({
      token: null,
      currentUser: null,
      isAuthenticated: false,
    });
  },

  initSessionFromStorage: () => {
    const token = localStorage.getItem('jwt_token');
    const userId = localStorage.getItem('user_id');
    const username = localStorage.getItem('user_name');

    if (token && userId && username) {
      set({
        token,
        currentUser: { id: userId, username },
        isAuthenticated: true,
      });
    } else {
      set({
        token: null,
        currentUser: null,
        isAuthenticated: false,
      });
    }
  },
}));

