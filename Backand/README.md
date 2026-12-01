# Omuz CRM Backend

ASP.NET Core 10 modular monolith following the boundaries `Domain <- Application <- Infrastructure/Api`.

## Local start

1. Copy `.env.example` to `.env` and replace `JWT_KEY` and the seed password.
2. Start dependencies: `docker compose up -d postgres redis`.
3. Apply schema explicitly:
   `dotnet ef database update --project Backand/Infrastructure --startup-project Backand/Api`.
4. Seed roles/permissions and the first admin:
   `dotnet run --project Backand/Api -- --seed`.
5. Start API: `dotnet run --project Backand/Api`.

Swagger is available at `http://localhost:5000/swagger` (actual port is printed by ASP.NET). Health endpoints are `/health/live` and `/health/ready`.

## Verification

```bash
dotnet restore Backand/Omuz.sln
dotnet build Backand/Omuz.sln --no-restore
dotnet test Backand/Omuz.sln --no-build
```

Refresh tokens are sent by default through an HttpOnly cookie. Production secrets must be supplied through environment variables or a secret manager; migration is an explicit deployment step.
