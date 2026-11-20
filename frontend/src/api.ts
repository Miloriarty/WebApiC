export const API_URL = (import.meta.env.VITE_API_URL ?? 'http://localhost:5266').replace(/\/$/, '');

export type HttpMethod = 'GET' | 'POST' | 'PATCH';

export interface TokenClaims {
  sub: string;
  unique_name: string;
  role: string;
  exp: number;
}

export interface ApiResult {
  method: HttpMethod;
  path: string;
  withToken: boolean;
  time: Date;
  failure?: 'cors' | 'network';
  status?: number;
  ok?: boolean;
  data?: unknown;
  retryAfter?: string | null;
}

export async function request(
  method: HttpMethod,
  path: string,
  token?: string | null,
  body?: unknown,
): Promise<ApiResult> {
  const headers: Record<string, string> = {};
  if (token) headers.Authorization = `Bearer ${token}`;
  if (body !== undefined) headers['Content-Type'] = 'application/json';

  const info = { method, path, withToken: Boolean(token), time: new Date() };

  let response: Response;
  try {
    response = await fetch(API_URL + path, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    const apiAlive = await fetch(API_URL + '/api/Auth/me', { mode: 'no-cors' })
      .then(() => true)
      .catch(() => false);
    return { ...info, failure: apiAlive ? 'cors' : 'network' };
  }

  const text = await response.text();
  let data: unknown = null;
  
  try {
    data = text ? JSON.parse(text) : null;
  } catch {
    data = text;
  }

  return {
    ...info,
    status: response.status,
    ok: response.ok,
    data,
    retryAfter: response.headers.get('Retry-After'),
  };
}

export function decodeToken(token: string): TokenClaims | null {
  try {
    const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    const bytes = Uint8Array.from(atob(payload), (c) => c.charCodeAt(0));
    
    return JSON.parse(new TextDecoder().decode(bytes)) as TokenClaims;
  } catch {
    return null;
  }
}
