import { useState } from 'react';
import { API, call, decodeJwt, explain } from './api.js';

export default function App() {
  const [login, setLogin] = useState('ivanov');
  const [password, setPassword] = useState('Password123!');
  const [token, setToken] = useState(localStorage.getItem('token') || '');
  const [orderId, setOrderId] = useState(2);
  const [log, setLog] = useState([]);

  const claims = token ? decodeJwt(token) : null;

  function push(title, r) {
    setLog((l) => [{ id: Date.now() + Math.random(), title, r, time: new Date().toLocaleTimeString() }, ...l]);
  }

  async function run(title, method, path, opts) {
    const r = await call(method, path, opts);
    push(`${method} ${path} — ${title}`, r);
    return r;
  }

  async function doLogin(e) {
    e.preventDefault();
    const r = await run('вход', 'POST', '/api/auth/login', { body: { login, password } });
    if (r.ok) {
      localStorage.setItem('token', r.data.token);
      setToken(r.data.token);
    }
  }

  async function doRegister() {
    await run('регистрация', 'POST', '/api/auth/register', {
      body: { login, email: `${login}@example.com`, password },
    });
  }

  function logout() {
    localStorage.removeItem('token');
    setToken('');
  }

  async function spamLogin() {
    for (let i = 1; i <= 7; i++) {
      await run(`попытка ${i} с неверным паролем`, 'POST', '/api/auth/login', {
        body: { login, password: 'wrong-password' },
      });
    }
  }

  return (
    <div className="page">
      <h1>Store — клиент</h1>
      <p className="muted">
        Origin фронтенда: <b>{window.location.origin}</b> → API: <b>{API}</b>
      </p>

      <div className="grid">
        <section className="card">
          <h2>Вход</h2>
          <form onSubmit={doLogin}>
            <input value={login} onChange={(e) => setLogin(e.target.value)} placeholder="Логин" />
            <input type="password" value={password} onChange={(e) => setPassword(e.target.value)} placeholder="Пароль" />
            <div className="row">
              <button type="submit">Войти</button>
              <button type="button" className="secondary" onClick={doRegister}>Зарегистрироваться</button>
            </div>
          </form>
          <p className="muted">Тестовые: admin / Admin123!, sidorov (менеджер), ivanov, petrova, smirnova — Password123!</p>
          <button className="warn" onClick={spamLogin}>Проверить rate limiting (7 неверных входов)</button>

          <h3>Токен</h3>
          {token ? (
            <>
              <div className="claims">
                <div>Пользователь: <b>{claims?.name}</b> (id {claims?.sub})</div>
                <div>Роль: <b>{claims?.role}</b></div>
                <div>Истекает: {claims?.exp ? new Date(claims.exp * 1000).toLocaleString() : '—'}</div>
              </div>
              <textarea readOnly value={token} rows={3} />
              <button className="secondary" onClick={logout}>Выйти (удалить токен)</button>
            </>
          ) : (
            <p className="muted">Токена нет — вы не авторизованы.</p>
          )}
        </section>

        <section className="card">
          <h2>Запросы к API</h2>
          <button onClick={() => run('каталог версии 1.0', 'GET', '/api/products?api-version=1.0')}>Товары 1.0 (плоский список)</button>
          <button onClick={() => run('каталог версии 2.0', 'GET', '/api/products?api-version=2.0')}>Товары 2.0 (вложенный каталог)</button>
          <button onClick={() => run('мои заказы, токен в заголовке', 'GET', '/api/orders/my', { token })}>Мои заказы (нужен токен)</button>
          <button onClick={() => run('защищённый метод БЕЗ токена', 'GET', '/api/orders/my')}>Мои заказы БЕЗ токена → 401</button>
          <button onClick={() => run('все заказы (policy StaffOnly)', 'GET', '/api/orders', { token })}>Все заказы (Менеджер/Админ)</button>
          <button onClick={() => run('список пользователей (policy AdminOnly)', 'GET', '/api/users', { token })}>Пользователи (только Админ)</button>
          <div className="row">
            <input type="number" value={orderId} onChange={(e) => setOrderId(e.target.value)} style={{ width: 80 }} />
            <button onClick={() => run('заказ по id (resource-based)', 'GET', `/api/orders/${orderId}`, { token })}>
              Открыть заказ по id
            </button>
          </div>
          <p className="muted">
            Заказ 1 — ivanov, 2 — petrova, 3 — smirnova. Войдите под ivanov и откройте заказ 2 — получите 403;
            под admin — 200.
          </p>
        </section>
      </div>

      <section className="card">
        <h2>Журнал ответов <button className="secondary small" onClick={() => setLog([])}>очистить</button></h2>
        {log.length === 0 && <p className="muted">Пока пусто.</p>}
        {log.map((x) => (
          <div key={x.id} className={`entry ${x.r.ok ? 'ok' : x.r.status === 0 ? 'cors' : 'fail'}`}>
            <div className="title">[{x.time}] {x.title}</div>
            <div className="verdict">{explain(x.r)}</div>
            <pre>{x.r.networkError ? x.r.message : JSON.stringify(x.r.data, null, 2)}</pre>
          </div>
        ))}
      </section>
    </div>
  );
}
