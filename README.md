# Omuz CRM

CRM/SMS platform for educational organizations. The repository contains the four required applications:

- `Backand` — ASP.NET Core 10 API, Clean Architecture, EF Core/PostgreSQL, JWT/refresh rotation and branch-scoped authorization.
- `front` — React 19 portal for students, parents, teachers and employees.
- `Admin` — standalone Blazor WebAssembly administration client.
- `Manager` — standalone Blazor WebAssembly branch-management client.

## Run locally

```bash
cp .env.example .env
docker compose up -d postgres redis
dotnet ef database update --project Backand/Infrastructure --startup-project Backand/Api
dotnet run --project Backand/Api -- --seed
docker compose up --build
```

Local endpoints after compose starts:

- Portal: `http://localhost`
- Admin: `http://localhost:5001`
- Manager: `http://localhost:5002`
- API/Swagger: `http://localhost:8080/swagger`

Replace all values in `.env` before non-local deployment. Database migration and seed are explicit operations; the API does not migrate production databases during startup.

## Verification

```bash
dotnet build Backand/Omuz.sln
dotnet test Backand/Omuz.sln
npm --prefix front run build
npm --prefix front test
dotnet build Admin/Admin.csproj
dotnet build Manager/Manager.csproj
```

See [backend guide](Backand/README.md), [architecture](docs/ARCHITECTURE.md), and [role matrix](docs/ROLE_MATRIX.md).
