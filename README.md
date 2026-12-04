# Plant Alert

Mini Digital Manufacturing Operations portal for a pharma plant. A simulator produces machine telemetry, a background job turns threshold breaches into alerts, and Operators and Supervisors acknowledge alerts and log maintenance.

- API: C# / .NET 10, Microsoft SQL Server
- UI: Next.js (TypeScript)
- Local: Docker Compose. Azure: Bicep and Azure DevOps pipeline (defined, not deployed)

## 1. Settings (both options)

```powershell
Copy-Item .env.example .env
```

| Name | What to put |
|---|---|
| `SA_PASSWORD` | database password, 8+ characters with upper, lower, digit and symbol. Do not use `;` `=` `$` or quotes (breaks the connection string) |
| `AUTH_SIGNING_KEY` | random text, 32+ characters |
| `OPERATOR_PASSWORD` | password for `operator` |
| `SUPERVISOR_PASSWORD` | password for `supervisor` |
| `NOTIFICATIONS_WEBHOOK_URL` | optional: Slack or Teams webhook for Critical alerts |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | optional: Application Insights |

## 2a. Run with Docker

```powershell
docker compose up --build -d
```

- UI: http://localhost:3000
- API: http://localhost:5117
- Health: http://localhost:5117/health
- Swagger: set `SWAGGER_ENABLED=true` in `.env`, run `docker compose up -d api`, open http://localhost:5117/swagger

Stop: `docker compose down`. `docker compose down -v` also deletes the database.

## 2b. Run without Docker

Needs .NET SDK 10, Node.js 24, SQL Server.

1. Once, set secrets (values from `.env`):

   ```powershell
   dotnet user-secrets set "ConnectionStrings:Sql" "Server=localhost,1433;Database=PlantAlert;User Id=sa;Password=<SA_PASSWORD>;TrustServerCertificate=True" --project api/PlantAlert.Api
   dotnet user-secrets set "Auth:SigningKey" "<AUTH_SIGNING_KEY>" --project api/PlantAlert.Api
   dotnet user-secrets set "Auth:Users:operator:Password" "<OPERATOR_PASSWORD>" --project api/PlantAlert.Api
   dotnet user-secrets set "Auth:Users:supervisor:Password" "<SUPERVISOR_PASSWORD>" --project api/PlantAlert.Api
   ```

2. API (creates database on first start):

   ```powershell
   dotnet run --project api/PlantAlert.Api
   ```

3. UI, second terminal:

   ```powershell
   cd ui
   npm install
   npm run dev
   ```

No SQL Server? `docker compose up -d sql`, then use `SA_PASSWORD` from `.env`.

## 3. Log in

Open http://localhost:3000, log in as `operator` or `supervisor`.

| | Operator | Supervisor |
|---|---|---|
| View machines, telemetry, alerts | yes | yes |
| Acknowledge alerts | yes | yes |
| Log maintenance | no | yes |
| Add, edit, retire machines and limits | no | yes |

## 4. API

Auth: `Authorization: Bearer <token>` on every call except the public ones.

| Method | Route | Who |
|---|---|---|
| POST | `/api/auth/login` | public |
| GET | `/health` | public |
| GET | `/api/machines`, `/api/machines/{id}` | any login |
| GET | `/api/machines/{id}/telemetry?take=` | any login |
| POST | `/api/machines`, PUT/DELETE `/api/machines/{id}` (retire) | Supervisor |
| POST | `/api/telemetry` | any login |
| GET | `/api/alerts?status=&machineId=`, `/api/alerts/{id}` | any login |
| POST | `/api/alerts/{id}/acknowledge` | any login |
| GET | `/api/maintenance?machineId=` | any login |
| POST | `/api/maintenance` | Supervisor |
| GET | `/api/events` (live signal, SSE) | any login |

## 5. Simulator and evaluator

- Simulator writes one reading per machine every 5 s. About 10% are out of range on purpose.
- Off: set `Simulator__Enabled=false` (env var) or `Simulator:Enabled` in user-secrets.
- Evaluator runs every 10 s and turns breaches into alerts.

## 6. External service (webhook)

1. Create an incoming webhook URL (Slack or Teams), or use https://webhook.site and copy your unique URL.
2. Set `NOTIFICATIONS_WEBHOOK_URL` in `.env`, then `docker compose up -d api`.
3. Trigger a Critical breach (temperature more than 10% over a limit). One message arrives per Critical alert.

Empty URL = no call. Webhook URL is a secret: do not commit it.

## 7. Azure (defined, not deployed)

- `infra/main.bicep`: Log Analytics, Application Insights, Container Registry, Key Vault, Azure SQL, App Service plan, two container Web Apps (API, UI) with managed identities.
- `azure-pipelines.yml`: Build stage (restore, build, test, UI lint and build). Deploy stage on `main`: Bicep, image push, app restart.
- Validate: `az bicep build --file infra/main.bicep` and `az bicep lint --file infra/main.bicep`.
- Pipeline needs: service connection `plantalert-azure`; variable group `plantalert-secrets` with `sqlAdminPassword`, `authSigningKey`, `operatorPassword`, `supervisorPassword`, `webhookUrl`.

## 8. Layout

```
api/PlantAlert.Api/          .NET API (Endpoints, Services, Data, Auth, Migrations)
api/PlantAlert.Api.Tests/    unit and integration tests
ui/                          Next.js UI (app, components, lib)
infra/main.bicep             Azure resources
docker-compose.yml           sql, api, ui
azure-pipelines.yml          CI/CD
docs/                        implementation guide, run-and-test, demo script
```

## Run tests

```powershell
dotnet test api/PlantAlert.Api.Tests
dotnet test api/PlantAlert.Api.Tests --filter "FullyQualifiedName!~Integration"
```

First needs a container engine (integration tests start SQL Server). 46 tests, about 30 to 45 s. Second runs unit tests only.

## Decisions

- Minimal APIs, no repository or service layer.
- Background jobs in the API, not an Azure Function (no extra host; logic is a pure class).
- Migrations run on startup (production: run from pipeline).
- Server-Sent Events for live updates (one-way, no library; one instance only).
- Local JWT with configured users, not Entra ID (runs offline; swap issuer later).
- Enums stored as strings. Machine status comes from latest reading. Machines soft-deleted.

## Assumptions

- Operator: view and acknowledge. Supervisor: also maintenance and machine and limit management.
- Severity: Critical when more than 10% past the limit, otherwise Warning.
- One open alert per machine + metric. New alert only after acknowledge.
- Webhook: Critical only, text with machine, metric, value, limit.
- Limit changes apply on next evaluator run; old alerts keep old limit.
- Retired machine: simulator skips it; new telemetry and maintenance rejected; open alerts stay until acknowledged.

## Known limits

- Evaluator watermark in memory: restart skips readings written while API was down.
- One API instance (live updates are in-memory).
- Token stored in localStorage.
- Maintenance not linked to alerts. No Resolved or Closed status.
- Azure not deployed. SQL uses SQL authentication with an Azure-services firewall rule, no VNet.
