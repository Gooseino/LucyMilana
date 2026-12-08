export const API = import.meta.env.VITE_API_URL || 'http://localhost:5080';

/** Универсальный запрос. Никогда не бросает исключение: сетевая/CORS-ошибка возвращается как status = 0. */
export async function call(method, path, { body, token } = {}) {
  const headers = {};
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  if (token) headers['Authorization'] = `Bearer ${token}`;
  try {
    const res = await fetch(API + path, {
      method,
      headers,
      body: body !== undefined ? JSON.stringify(body) : undefined,
    });
    const text = await res.text();
    let data = null;
    try { data = text ? JSON.parse(text) : null; } catch { data = text; }
    return { ok: res.ok, status: res.status, data, retryAfter: res.headers.get('Retry-After') };
  } catch (e) {
    // fetch выбрасывает TypeError, когда браузер блокирует ответ по CORS или сервер недоступен
    return { ok: false, status: 0, data: null, networkError: true, message: e.message };
  }
}

export function decodeJwt(token) {
  try {
    const b64 = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    const bytes = Uint8Array.from(atob(b64), (c) => c.charCodeAt(0));
    return JSON.parse(new TextDecoder().decode(bytes));
  } catch {
    return null;
  }
}

export function explain(r) {
  if (r.status === 0) return '⛔ Запрос заблокирован браузером (CORS) или сервер недоступен';
  if (r.status === 401) return '🔒 401 — нет токена, он просрочен или неверен / неверный логин-пароль';
  if (r.status === 403) return '🚫 403 — токен есть, но роли или принадлежности ресурса недостаточно';
  if (r.status === 429) return `⏳ 429 — превышен лимит попыток входа${r.retryAfter ? `, повторите через ${r.retryAfter} с` : ''}`;
  if (r.ok) return `✅ ${r.status} — успех`;
  return `⚠️ ${r.status}`;
}
