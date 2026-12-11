# Sample App (Task Tracker)

A tiny React + .NET app used as the test project for the SDLC automation platform.

## Structure
- `backend/TaskApi`: .NET minimal API with EF Core and SQLite
- `frontend/task-ui`: React screen (coming next)

## Run the API
cd backend/TaskApi
dotnet ef database update
dotnet run

## Endpoints
- GET /api/tasks
- POST /api/tasks
- GET /openapi/v1.json (API description)
