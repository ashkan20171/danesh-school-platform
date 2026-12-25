const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'https://localhost:7001/api';

export function getAccessToken() { return sessionStorage.getItem('danesh_access_token'); }
export function clearSession() {
  sessionStorage.removeItem('danesh_access_token');
  sessionStorage.removeItem('danesh_refresh_token');
  sessionStorage.removeItem('danesh_user');
}
export function getSessionUser() {
  try { return JSON.parse(sessionStorage.getItem('danesh_user') || 'null'); } catch { return null; }
}
export async function apiRequest(path, options = {}) {
  const headers = new Headers(options.headers || {});
  if (!(options.body instanceof FormData) && options.body) headers.set('Content-Type', 'application/json');
  if (getAccessToken()) headers.set('Authorization', `Bearer ${getAccessToken()}`);
  const response = await fetch(`${API_BASE_URL}${path}`, { ...options, headers });
  if (response.status === 401) clearSession();
  if (!response.ok) {
    const error = await response.json().catch(() => ({}));
    const exception = new Error(error.message || error.title || `Request failed (${response.status})`); Object.assign(exception, error); throw exception;
  }
  if (response.status === 204) return null;
  return response.json();
}
export async function login(email, password, mfaCode, tenantSlug = 'danesh-school') {
  const result = await apiRequest('/auth/login', { method: 'POST', body: JSON.stringify({ email, password, mfaCode: mfaCode || null, tenantSlug }) });
  sessionStorage.setItem('danesh_access_token', result.accessToken);
  sessionStorage.setItem('danesh_refresh_token', result.refreshToken);
  sessionStorage.setItem('danesh_user', JSON.stringify({ fullName: result.fullName, role: result.role, tenantId: result.tenantId, tenantSlug }));
  return result;
}
