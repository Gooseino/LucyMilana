# Store — практическая работа №3 (JWT, policy-based авторизация, CORS, rate limiting)

## Состав
- `StoreApi/` — ASP.NET Core 8 Web API (Controller → Service → Repository, EF Core, AutoMapper)
- `store-frontend/` — React (Vite) клиент на origin `http://localhost:5173`
- `db/01_fix_isactive.sql` — доп. скрипт к вашей БД Store (IsActive → NOT NULL)

## Запуск
1. Выполните ваш SQL-скрипт создания БД `Store`, затем `db/01_fix_isactive.sql`.
2. В `StoreApi/appsettings.json` поправьте `ConnectionStrings:Default` под свой SQL Server.
3. `cd StoreApi && dotnet run` → Swagger: http://localhost:5080/swagger
   При первом старте пароли тестовых пользователей автоматически заменяются настоящими хешами PasswordHasher.
4. `cd store-frontend && npm install && npm run dev` → http://localhost:5173

## Тестовые пользователи
| Логин | Пароль | Роль |
|---|---|---|
| admin | Admin123! | Администратор |
| sidorov | Password123! | Менеджер |
| ivanov / petrova / smirnova | Password123! | Покупатель |

## Проверка CORS
Origin фронтенда задан в `appsettings.json` → `Cors:AllowedOrigins`. Замените его на другой, перезапустите API —
фронтенд покажет блокировку (status 0, фиолетовая запись в журнале).
