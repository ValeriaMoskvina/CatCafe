import { request } from '@shared/api/httpClient';
import { AuthResponse, LoginDto, RegisterDto, User } from '../model/types';
import { APP_CONFIG } from '@shared/config';

export const authApi = {
  getMe: (): Promise<User> => {
    return request<User>(`${APP_CONFIG.API_BASE_URL}/users/me`);
  },

  register: (dto: RegisterDto): Promise<AuthResponse> => {
    return request<AuthResponse>(`${APP_CONFIG.API_BASE_URL}/auth/register`, {
      method: 'POST',
      body: JSON.stringify(dto),
    });
  },

  login: (dto: LoginDto): Promise<AuthResponse> => {
    return request<AuthResponse>(`${APP_CONFIG.API_BASE_URL}/auth/login`, {
      method: 'POST',
      body: JSON.stringify(dto),
    });
  },

  refresh: (refreshToken: string): Promise<AuthResponse> => {
    return request<AuthResponse>(`${APP_CONFIG.API_BASE_URL}/auth/refresh`, {
      method: 'POST',
      body: JSON.stringify({ refreshToken }),
    });
  },
};

