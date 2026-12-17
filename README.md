# Task Manager — ASP.NET Core Web API & Angular 22

A full-stack task management application built with an **ASP.NET Core Web API** (`api/`), **xUnit** unit and integration tests (`api.Tests/`), and an **Angular 22** frontend (`frontend/`).

## Features & Deliverables

- **OpenAPI Documentation:** Served at `/openapi/v1.json` in development.
- **Task CRUD with Paging & Filtering:** Create, read, update, and delete tasks with `status` filtering (`Todo`, `InProgress`, `Done`) and `page` / `pageSize` pagination.
- **Service Layer, Health & Structured Logging:** Business logic encapsulated in `TaskService` (`ITaskService`), health check at `/health`, and HTTP request/status logging via Serilog.
- **EF Core Persistence & Categories:** SQLite database (`tasks.db`) with `Category` ↔ `TaskItem` relationship, seeded categories (`Work`, `Personal`, `Learning`), and committed EF Core migrations.
- **Consistent Error Responses:** Global exception handling and status code pages returning RFC 7807 `ProblemDetails` JSON for `400`, `401`, `403`, `404`, and `500` responses.
- **JWT Authentication & Role Authorization:** Protected task endpoints (`401` without a valid token); `DELETE /api/tasks/{id}` restricted to the `Admin` role (`403` for `User` role).
- **Angular 22 Frontend:** Standalone components using Signals (`signal`, `computed`), `inject()`, reactive forms, and a functional HTTP interceptor that attaches JWT tokens and surfaces `ProblemDetails` errors.
