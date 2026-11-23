import { ProblemDetails } from '../types/problemDetails';
import { useToastStore } from '../ui/Toast/toastStore';
import { APP_CONFIG } from '../config';

export class ApiError extends Error {
  public status: number;
  public problemDetails?: ProblemDetails;

  constructor(status: number, message: string, problemDetails?: ProblemDetails) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.problemDetails = problemDetails;
  }
}

interface RequestOptions extends RequestInit {
  params?: Record<string, string | number | boolean | undefined>;
}

export function isJwtExpiringSoon(token: string, bufferSeconds = 60): boolean {
  try {
    const parts = token.split('.');
    if (parts.length < 2) return true;
    const base64Url = parts[1];
    const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
    const jsonPayload = decodeURIComponent(
      atob(base64)
        .split('')
        .map((c) => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
        .join('')
    );
    const payload = JSON.parse(jsonPayload);
    if (typeof payload.exp !== 'number') return false;
    const nowSeconds = Math.floor(Date.now() / 1000);
    return payload.exp - nowSeconds <= bufferSeconds;
  } catch {
    return false;
  }
}

let refreshPromise: Promise<string | null> | null = null;

export async function refreshAccessToken(): Promise<string | null> {
  if (refreshPromise) {
    return refreshPromise;
  }

  const refreshToken = localStorage.getItem('refresh_token');
  if (!refreshToken) {
    return null;
  }

  refreshPromise = (async () => {
    try {
      const response = await fetch(`${APP_CONFIG.API_BASE_URL}/auth/refresh`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          Accept: 'application/json, application/problem+json',
        },
        body: JSON.stringify({ refreshToken }),
      });

      if (!response.ok) {
        localStorage.removeItem('jwt_token');
        localStorage.removeItem('refresh_token');
        localStorage.removeItem('user_id');
        localStorage.removeItem('user_name');
        localStorage.removeItem('user_email');
        if (typeof window !== 'undefined') {
          window.dispatchEvent(new CustomEvent('auth:expired'));
        }
        return null;
      }

      const data = await response.json();
      if (data && data.token) {
        localStorage.setItem('jwt_token', data.token);
        if (data.refreshToken) {
          localStorage.setItem('refresh_token', data.refreshToken);
        }
        if (typeof window !== 'undefined') {
          window.dispatchEvent(new CustomEvent('auth:refreshed', { detail: data }));
        }
        return data.token as string;
      }
      return null;
    } catch {
      return null;
    } finally {
      refreshPromise = null;
    }
  })();

  return refreshPromise;
}

export async function request<T>(endpoint: string, options: RequestOptions = {}, isRetry = false): Promise<T> {
  const { params, headers, ...restOptions } = options;

  let url = endpoint;
  if (params) {
    const searchParams = new URLSearchParams();
    Object.entries(params).forEach(([key, value]) => {
      if (value !== undefined) {
        searchParams.append(key, String(value));
      }
    });
    const queryString = searchParams.toString();
    if (queryString) {
      url += `${url.includes('?') ? '&' : '?'}${queryString}`;
    }
  }

  const isAuthEndpoint = endpoint.includes('/auth/login') ||
                         endpoint.includes('/auth/register') ||
                         endpoint.includes('/auth/refresh');

  let token = localStorage.getItem('jwt_token');

  if (!isAuthEndpoint && token && isJwtExpiringSoon(token) && localStorage.getItem('refresh_token')) {
    const freshToken = await refreshAccessToken();
    if (freshToken) {
      token = freshToken;
    }
  }

  const requestHeaders: Record<string, string> = {
    Accept: 'application/json, application/problem+json',
    ...(options.body ? { 'Content-Type': 'application/json' } : {}),
    ...(headers as Record<string, string>),
  };

  if (token) {
    requestHeaders['Authorization'] = `Bearer ${token}`;
  }

  let response: Response;
  try {
    response = await fetch(url, {
      ...restOptions,
      headers: requestHeaders,
    });
  } catch (error) {
    const errorMessage = error instanceof Error ? error.message : 'Сетевая ошибка при обращении к серверу';
    useToastStore.getState().showToast({
      type: 'error',
      title: 'Ошибка соединения',
      message: errorMessage,
    });
    throw new ApiError(0, errorMessage);
  }

  if (response.status === 401 && !isAuthEndpoint && !isRetry) {
    const refreshedToken = await refreshAccessToken();
    if (refreshedToken) {
      return request<T>(endpoint, options, true);
    }

    useToastStore.getState().showToast({
      type: 'error',
      title: 'Сессия истекла',
      message: 'Время авторизации истекло. Пожалуйста, войдите снова.',
    });
    throw new ApiError(401, 'Время авторизации истекло. Пожалуйста, войдите снова.');
  }

  const contentType = response.headers.get('content-type') || '';
  const isJson = contentType.includes('application/json') || contentType.includes('application/problem+json');

  let responseData: unknown = null;
  if (isJson) {
    try {
      responseData = await response.json();
    } catch {
      responseData = null;
    }
  } else {
    try {
      responseData = await response.text();
    } catch {
      responseData = null;
    }
  }

  if (!response.ok) {
    let errorMessage = `Ошибка запроса (${response.status})`;
    let problemDetails: ProblemDetails | undefined;

    if (responseData && typeof responseData === 'object') {
      problemDetails = responseData as ProblemDetails;
      if (problemDetails.detail) {
        errorMessage = problemDetails.detail;
      } else if (problemDetails.title) {
        errorMessage = problemDetails.title;
      }
    } else if (typeof responseData === 'string' && responseData.trim().length > 0) {
      errorMessage = responseData;
    }

    useToastStore.getState().showToast({
      type: 'error',
      title: problemDetails?.title || 'Ошибка сервера',
      message: errorMessage,
    });

    throw new ApiError(response.status, errorMessage, problemDetails);
  }

  return responseData as T;
}

