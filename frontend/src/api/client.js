import axios from 'axios';

const baseURL = import.meta.env.VITE_API_BASE_URL || '/api';

/**
 * Axios instance for the API.
 * - Adds the in-memory access token to every request.
 * - Refreshes the access token shortly before it expires (public endpoints would otherwise silently
 *   treat an expired token as anonymous).
 * - On 401 refreshes the session once (refresh token is an HttpOnly cookie) and retries the request.
 * The access token is kept only in memory, never in localStorage, so XSS cannot steal a long-lived credential.
 */
export const api = axios.create({ baseURL, withCredentials: true });

const REFRESH_BEFORE_EXPIRY_MS = 30_000;

let accessToken = null;
let accessTokenExpiresAt = 0;
let sessionExpiredHandler = () => {};
let refreshPromise = null;

export function setAccessToken(token, expiresAt = null) {
  accessToken = token;
  accessTokenExpiresAt = token && expiresAt ? new Date(expiresAt).getTime() : 0;
}

export function onSessionExpired(handler) {
  sessionExpiredHandler = handler;
}

/** Exchanges the refresh cookie for a new access token. Concurrent callers share one request. */
export function refreshSession() {
  if (!refreshPromise) {
    refreshPromise = axios
      .post(`${baseURL}/auth/refresh`, null, { withCredentials: true })
      .then((response) => {
        const session = response.data.data;
        setAccessToken(session.accessToken, session.accessTokenExpiresAt);
        return session;
      })
      .finally(() => {
        refreshPromise = null;
      });
  }
  return refreshPromise;
}

api.interceptors.request.use(async (config) => {
  const expiresSoon = accessToken && accessTokenExpiresAt - Date.now() < REFRESH_BEFORE_EXPIRY_MS;
  if (expiresSoon && !config.url?.startsWith('/auth/')) {
    try {
      await refreshSession();
    } catch {
      // the request goes out without a valid token; a 401 is handled below
    }
  }
  if (accessToken) {
    config.headers.Authorization = `Bearer ${accessToken}`;
  }
  return config;
});

api.interceptors.response.use(
  (response) => response,
  async (error) => {
    const original = error.config;
    const isAuthCall = original?.url?.startsWith('/auth/');
    if (error.response?.status === 401 && original && !original._retried && !isAuthCall) {
      original._retried = true;
      try {
        await refreshSession();
        return api(original);
      } catch {
        setAccessToken(null);
        sessionExpiredHandler();
      }
    }
    return Promise.reject(error);
  },
);

/** Unwraps the { success, data, message } envelope. */
export const unwrap = (response) => response.data?.data;
