# StudentHub

CRUD веб-қосымша / CRUD веб-приложение для управления списком студентов.

**Стек:** Angular 21 · ASP.NET Core 10 Web API · PostgreSQL 17

## Что умеет приложение

- показывать список студентов;
- искать по имени, email и специальности;
- добавлять, редактировать и удалять записи;
- проверять обязательные поля, формат email и номер курса;
- хранить данные в PostgreSQL.

## Структура проекта

```text
studenthub/
├── backend/StudentHub.Api/   # ASP.NET Core REST API
├── frontend/                 # Angular клиент
└── docker-compose.yml         # PostgreSQL для локальной разработки
```

## Запуск

Нужны Docker, .NET 10 SDK, Node.js 20.19+ и npm.

### 1. Запустить PostgreSQL

Из корня проекта:

```bash
docker compose up -d postgres
```

Локальные параметры БД уже указаны в `backend/StudentHub.Api/appsettings.json`.
Для локальной разработки используются база `studenthub`, пользователь `studenthub` и пароль `studenthub_dev_password`.

### 2. Запустить API

В отдельном терминале:

```bash
cd backend/StudentHub.Api
dotnet run
```

API будет доступен по адресу `http://localhost:5000`; проверка состояния — `http://localhost:5000/health`.
При первом запуске API создаёт таблицу `students` и добавляет три демонстрационные записи.

### 3. Запустить Angular

В другом терминале:

```bash
cd frontend
npm install
npm start
```

Откройте `http://localhost:4200`.

## REST API

| Метод | Адрес | Действие |
|---|---|---|
| `GET` | `/api/students` | список, необязательный поиск `?search=...` |
| `GET` | `/api/students/{id}` | одна запись |
| `POST` | `/api/students` | создание |
| `PUT` | `/api/students/{id}` | обновление |
| `DELETE` | `/api/students/{id}` | удаление |

## GitHub

Репозиторий подготовлен для публикации в GitHub. После создания remote можно отправить проект так:

```bash
git remote add origin https://github.com/<owner>/studenthub.git
git push -u origin main
```

