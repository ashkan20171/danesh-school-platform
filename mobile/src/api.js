import Constants from 'expo-constants';
import * as SecureStore from 'expo-secure-store';

const API_BASE = (process.env.EXPO_PUBLIC_API_BASE_URL || Constants.expoConfig?.extra?.apiBaseUrl || '').replace(/\/$/, '');
const ACCESS_KEY = 'danesh.accessToken';
const REFRESH_KEY = 'danesh.refreshToken';
const USER_KEY = 'danesh.user';

export async function saveSession(result) {
  await SecureStore.setItemAsync(ACCESS_KEY, result.accessToken);
  await SecureStore.setItemAsync(REFRESH_KEY, result.refreshToken);
  await SecureStore.setItemAsync(USER_KEY, JSON.stringify({ fullName: result.fullName, role: result.role }));
}
export async function getSession() {
  const [accessToken, refreshToken, userRaw] = await Promise.all([
    SecureStore.getItemAsync(ACCESS_KEY), SecureStore.getItemAsync(REFRESH_KEY), SecureStore.getItemAsync(USER_KEY)
  ]);
  let user = null;
  try { user = userRaw ? JSON.parse(userRaw) : null; } catch { user = null; }
  return { accessToken, refreshToken, user };
}
export async function clearSession() {
  await Promise.all([ACCESS_KEY, REFRESH_KEY, USER_KEY].map(key => SecureStore.deleteItemAsync(key)));
}
async function refreshAccessToken() {
  const refreshToken = await SecureStore.getItemAsync(REFRESH_KEY);
  if (!refreshToken) return null;
  const response = await fetch(`${API_BASE}/auth/refresh`, {
    method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ refreshToken })
  });
  if (!response.ok) { await clearSession(); return null; }
  const result = await response.json();
  await saveSession(result);
  return result.accessToken;
}
export async function apiRequest(path, options = {}, canRefresh = true) {
  if (!API_BASE) throw new Error('API URL is not configured. Set EXPO_PUBLIC_API_BASE_URL.');
  const { accessToken } = await getSession();
  const headers = { Accept: 'application/json', ...(options.headers || {}) };
  if (options.body && typeof options.body === 'string') headers['Content-Type'] = 'application/json';
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`;
  let response = await fetch(`${API_BASE}${path}`, { ...options, headers });
  if (response.status === 401 && canRefresh) {
    const nextToken = await refreshAccessToken();
    if (nextToken) response = await fetch(`${API_BASE}${path}`, { ...options, headers: { ...headers, Authorization: `Bearer ${nextToken}` } });
  }
  if (response.status === 204) return null;
  const body = await response.json().catch(() => ({}));
  if (!response.ok) throw new Error(body.message || body.title || `Request failed (${response.status})`);
  return body;
}
export async function signIn(email, password, mfaCode, tenantSlug = 'danesh-school') {
  const response = await fetch(`${API_BASE}/auth/login`, {
    method: 'POST', headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
    body: JSON.stringify({ email: email.trim(), password, mfaCode: mfaCode || null, tenantSlug })
  });
  const body = await response.json().catch(() => ({}));
  if (!response.ok) { const error = new Error(body.message || 'Unable to sign in.'); Object.assign(error, body); throw error; }
  await saveSession(body);
  return body;
}
export async function signOut() {
  const refreshToken = await SecureStore.getItemAsync(REFRESH_KEY);
  try { if (refreshToken) await apiRequest('/auth/logout', { method: 'POST', body: JSON.stringify({ refreshToken }) }); }
  finally { await clearSession(); }
}
