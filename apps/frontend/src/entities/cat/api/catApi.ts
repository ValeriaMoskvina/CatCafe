import { request } from '@shared/api/httpClient';
import { CatDto, CreateCatDto } from '../model/types';
import { APP_CONFIG } from '@shared/config';
import { Vector2D } from '@shared/lib';

export interface CafeFoodBowl {
  id: string;
  position: Vector2D;
}

export interface CafeMapDto {
  id?: string;
  width: number;
  height: number;
  entrancePosition?: Vector2D;
  foodBowls?: CafeFoodBowl[];
}

export const catApi = {
  getCats: (): Promise<CatDto[]> => {
    return request<CatDto[]>(`${APP_CONFIG.API_BASE_URL}/cafe/cats`);
  },

  getCafeMap: (): Promise<CafeMapDto> => {
    return request<CafeMapDto>(`${APP_CONFIG.API_BASE_URL}/cafe/map`);
  },

  createCat: (dto: CreateCatDto): Promise<CatDto> => {
    return request<CatDto>(`${APP_CONFIG.API_BASE_URL}/cats`, {
      method: 'POST',
      body: JSON.stringify(dto),
    });
  },

  feedCat: (catId: string): Promise<void> => {
    return request<void>(`${APP_CONFIG.API_BASE_URL}/cats/${catId}/feed`, {
      method: 'POST',
    });
  },

  petCat: (catId: string): Promise<void> => {
    return request<void>(`${APP_CONFIG.API_BASE_URL}/cats/${catId}/pet`, {
      method: 'POST',
    });
  },
};
