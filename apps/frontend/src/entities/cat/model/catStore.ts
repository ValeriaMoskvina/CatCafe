import { create } from 'zustand';
import { CafeMapDto } from '../api/catApi';
import { CatAction, CatDto, CatMovement, CatState } from './types';

export interface VisualEffect {
  id: string;
  catId: string;
  type: 'hearts' | 'food' | 'dust';
  expiresAt: number;
}

interface CatStoreState {
  cats: Record<string, CatDto>;
  cafeMap: CafeMapDto | null;
  selectedCatId: string | null;
  effects: VisualEffect[];
  isLoading: boolean;
  error: string | null;

  setCats: (cats: CatDto[]) => void;
  setCafeMap: (cafeMap: CafeMapDto) => void;
  upsertCat: (cat: CatDto) => void;
  updateMovement: (catId: string, movement: CatMovement) => void;
  updateState: (catId: string, state: Partial<CatState>) => void;
  setAction: (catId: string, action: CatAction) => void;
  markDied: (catId: string) => void;
  selectCat: (catId: string | null) => void;
  addEffect: (catId: string, type: 'hearts' | 'food' | 'dust', durationMs?: number) => void;
  cleanupExpiredEffects: (nowMs: number) => void;
  setLoading: (isLoading: boolean) => void;
  setError: (error: string | null) => void;
}

export const useCatStore = create<CatStoreState>((set) => ({
  cats: {},
  cafeMap: null,
  selectedCatId: null,
  effects: [],
  isLoading: false,
  error: null,

  setCats: (catList) => {
    const catsMap: Record<string, CatDto> = {};
    catList.forEach((c) => {
      catsMap[c.id] = c;
    });
    set({ cats: catsMap, error: null });
  },

  setCafeMap: (cafeMap) => set({ cafeMap }),

  upsertCat: (cat) => {
    set((state) => ({
      cats: {
        ...state.cats,
        [cat.id]: cat,
      },
    }));
  },

  updateMovement: (catId, movement) => {
    set((state) => {
      const current = state.cats[catId];
      if (!current) return state;

      if (movement.movementVersion <= current.movement.movementVersion) {
        return state;
      }

      return {
        cats: {
          ...state.cats,
          [catId]: {
            ...current,
            movement,
          },
        },
      };
    });
  },

  updateState: (catId, partialState) => {
    set((state) => {
      const current = state.cats[catId];
      if (!current) return state;

      return {
        cats: {
          ...state.cats,
          [catId]: {
            ...current,
            state: {
              ...current.state,
              ...partialState,
            },
          },
        },
      };
    });
  },

  setAction: (catId, action) => {
    set((state) => {
      const current = state.cats[catId];
      if (!current) return state;

      return {
        cats: {
          ...state.cats,
          [catId]: {
            ...current,
            movement: {
              ...current.movement,
              action,
            },
          },
        },
      };
    });
  },

  markDied: (catId) => {
    set((state) => {
      const current = state.cats[catId];
      if (!current) return state;

      return {
        cats: {
          ...state.cats,
          [catId]: {
            ...current,
            isAlive: false,
            state: { ...current.state, health: 0 },
          },
        },
      };
    });
  },

  selectCat: (catId) => {
    set({ selectedCatId: catId });
  },

  addEffect: (catId, type, durationMs = 2500) => {
    const effect: VisualEffect = {
      id: Math.random().toString(36).substring(2, 9),
      catId,
      type,
      expiresAt: Date.now() + durationMs,
    };
    set((state) => ({ effects: [...state.effects, effect] }));
  },

  cleanupExpiredEffects: (nowMs) => {
    set((state) => ({
      effects: state.effects.filter((e) => e.expiresAt > nowMs),
    }));
  },

  setLoading: (isLoading) => set({ isLoading }),
  setError: (error) => set({ error }),
}));

