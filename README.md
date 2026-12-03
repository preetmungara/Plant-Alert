# Plant Alert

Mini Digital Manufacturing Operations portal for a pharma plant. A simulator produces machine telemetry, a background job turns threshold breaches into alerts, and Operators and Supervisors acknowledge alerts and log maintenance.

- API: C# / .NET 10, Microsoft SQL Server
- UI: Next.js (TypeScript)
- Local: Docker Compose. Azure: Bicep and Azure DevOps pipeline (defined, not deployed)

## 1. Settings (both options)

Create your settings file:

```powershell
Copy-Item .env.example .env
```

Open `.env` and fill in the values:

| Name | What to put |
|---|---|
| `SA_PASSWORD` | database password, 8+ characters with upper, lower, digit and symbol |
| `AUTH_SIGNING_KEY` | any random text, 32+ characters |
| `OPERATOR_PASSWORD` | password for the `operator` user |
| `SUPERVISOR_PASSWORD` | password for the `supervisor` user |
| `NOTIFICATIONS_WEBHOOK_URL` | optional: Slack or Teams webhook for Critical alerts |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | optional: Azure Application Insights |

## 2a. Run with Docker

Needs Docker with Compose (Docker Desktop or Rancher Desktop), running.

```powershell
docker compose up --build -d
```

- UI: http://localhost:3000
- API: http://localhost:5117
- Health: http://localhost:5117/health

Swagger in Docker: set `SWAGGER_ENABLED=true` in `.env`, run `docker compose up -d api`, open http://localhost:5117/swagger.

Stop with `docker compose down`. `docker compose down -v` also deletes the database.

## 2b. Run without Docker

Needs .NET SDK 10, Node.js 24 and a reachable SQL Server (local install, Express, or any server you have).

1. Give the API its settings, once. Use your own SQL Server connection string and the values from `.env`:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:Sql" "Server=localhost,1433;Database=PlantAlert;User Id=sa;Password=<SA_PASSWORD>;TrustServerCertificate=True" --project api/PlantAlert.Api
   dotnet user-secrets set "Auth:SigningKey" "<AUTH_SIGNING_KEY>" --project api/PlantAlert.Api
   dotnet user-secrets set "Auth:Users:operator:Password" "<OPERATOR_PASSWORD>" --project api/PlantAlert.Api
   dotnet user-secrets set "Auth:Users:supervisor:Password" "<SUPERVISOR_PASSWORD>" --project api/PlantAlert.Api
   ```

2. Start the API (creates the database on first start):

   ```powershell
   dotnet run --project api/PlantAlert.Api
   ```

3. In a second terminal, start the UI:

   ```powershell
   cd ui
   npm install
   npm run dev
   ```

- UI: http://localhost:3000
- API: http://localhost:5117
- Swagger: http://localhost:5117/swagger (log in at `/api/auth/login`, then use Authorize). Served here automatically.

No SQL Server? Start one with `docker compose up -d sql` and use `Server=localhost,1433;...` with `SA_PASSWORD` from `.env`.

## 3. Log in

Open http://localhost:3000 and log in as `operator` or `supervisor` with the passwords from `.env`. Within a minute the dashboard shows machines going out of range. Alerts pop up top right and the tab title shows the open count.

| | Operator | Supervisor |
|---|---|---|
| View machines, telemetry, alerts | yes | yes |
| Acknowledge alerts | yes | yes |
| Log maintenance | no | yes |
| Add, edit, retire machines and limits | no | yes |

## Run tests

```powershell
dotnet test api/PlantAlert.Api.Tests
```

Needs a container engine running (integration tests start SQL Server). About 30 to 45 seconds, 45 tests.
