import { ProblemDetails } from '../types/problemDetails';
import { useToastStore } from '../ui/Toast/toastStore';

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

export async function request<T>(endpoint: string, options: RequestOptions = {}): Promise<T> {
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

  const token = localStorage.getItem('jwt_token');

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

