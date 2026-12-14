# Kasi Street Football

Kasi Street Football contains the Unity 6 street-soccer game and a separate ASP.NET Core 8 backend. The backend is organized as a small layered solution:

- `src/KasiStreetFootball.Core`: domain entities, service contracts, validation and standings logic.
- `src/KasiStreetFootball.Infrastructure`: EF Core SQL Server context, Identity storage, repositories, seed data and migrations.
- `src/KasiStreetFootball.Api`: controllers, DTOs, JWT authentication, global error handling and Swagger.
- `tests/KasiStreetFootball.Tests`: xUnit service-layer tests with Moq.

The four football entities are `Team`, `Player`, `Match`, and `Venue`. A team has players; matches reference distinct home and away teams and a venue. Completed fixtures feed the league standings; player goal totals feed the scorer table.

## Run with Docker (recommended)

Install Docker Desktop, then set local-only secrets in PowerShell and start the API and SQL Server:

```powershell
$env:MSSQL_SA_PASSWORD = 'KasiLocal!Sql2026'
$env:JWT_SIGNING_KEY = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
$env:BOOTSTRAP_ADMIN_EMAIL = 'admin@example.test'
$env:BOOTSTRAP_ADMIN_PASSWORD = 'ChangeThis!DevelopmentOnly123'
docker compose up --build
```

Open Swagger at <http://localhost:8080/swagger> and health status at <http://localhost:8080/health>. Docker Compose waits for SQL Server to pass its health check. On startup, the API applies EF migrations and inserts sample teams, players, venue and fixtures if the database is empty. Do not reuse the example SQL password outside a local development machine.

## Run locally with SQL Server LocalDB

Install the .NET 8 SDK and SQL Server LocalDB. The default development connection string targets `(localdb)\MSSQLLocalDB`; edit `src/KasiStreetFootball.Api/appsettings.json` if your SQL Server instance differs.

```powershell
$env:Jwt__Key = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
$env:BootstrapAdmin__Email = 'admin@example.test'
$env:BootstrapAdmin__Password = 'ChangeThis!DevelopmentOnly123'
dotnet run --project src/KasiStreetFootball.Api
```

The development settings include a clearly marked, non-production JWT key for convenience. Override it with `Jwt__Key` for local work; production startup rejects the development key and requires a signing key of at least 32 bytes.

## Build, test and migrations

```powershell
dotnet restore src/KasiStreetFootball.Backend.sln
dotnet build src/KasiStreetFootball.Backend.sln --configuration Release --no-restore
dotnet test tests/KasiStreetFootball.Tests/KasiStreetFootball.Tests.csproj --configuration Release
```

Install the EF CLI if needed and create future migrations from the repository root:

```powershell
dotnet tool install --global dotnet-ef --version 8.0.29
dotnet ef migrations add DescribeYourChange --project src/KasiStreetFootball.Infrastructure --startup-project src/KasiStreetFootball.Api --output-dir Persistence/Migrations
```

The API applies checked-in migrations on startup. CI builds the solution and runs the service tests on every push and pull request.

## API overview

| Method | Route | Access | Purpose |
|---|---|---|---|
| POST | `/api/auth/register` | Public | Create an account and receive a JWT |
| POST | `/api/auth/login` | Public | Authenticate and receive a JWT |
| GET/POST | `/api/players` | GET public, POST Admin JWT | List/create players |
| GET | `/api/players/top-scorers?count=10` | Public | Ranked scorer query |
| GET/POST | `/api/teams` | GET public, POST Admin JWT | List/create teams |
| GET/POST | `/api/venues` | GET public, POST Admin JWT | List/create venues |
| GET | `/api/matches/upcoming` | Public | Upcoming scheduled fixtures |
| GET | `/api/matches/standings` | Public | Played/won/drawn/lost, goals and points |
| GET/POST | `/api/matches` | GET public, POST Admin JWT | Read/create fixtures |
| PATCH | `/api/matches/{id}/result` | Admin JWT | Record a result and complete a fixture |

Use the Swagger **Authorize** control to send a bearer token. Register passwords must satisfy the ASP.NET Identity policy (8+ characters with uppercase, lowercase, a digit and a symbol). Public registration grants a read-only `User` role. Only `Admin` tokens can create records or submit results; configure both `BOOTSTRAP_ADMIN_EMAIL` and `BOOTSTRAP_ADMIN_PASSWORD` to provision the initial administrator. Use development-only values for local runs and never commit real passwords.
