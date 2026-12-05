export interface User {
  id: string;
  username: string;
  email?: string;
  catIds?: string[];
}

export interface AuthResponse {
  token: string;
  userId: string;
  username: string;
  email?: string;
  refreshToken?: string;
}

export interface RefreshTokenDto {
  refreshToken: string;
}

export interface LoginDto {
  email: string;
  password: string;
}

export interface RegisterDto {
  username: string;
  email: string;
  password: string;
}

