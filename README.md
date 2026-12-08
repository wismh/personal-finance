# Finance: Personal Budget & Analytics

A full-stack web application for tracking personal finances across several currencies, built with **ASP.NET Core (.NET 10)**, **PostgreSQL 18** and **React 19 + TypeScript**. It records income, expenses and transfers between accounts, keeps monthly budgets per category, books recurring payments in the background and turns everything into analytics written in plain SQL.

The project is a portfolio-grade, production-ready MVP. Balances are never stored but computed from operations, data integrity is enforced by the database itself (`CHECK` constraints, composite foreign keys, unique indexes), every user sees only their own data, and the frontend is hand-written HTML5 and CSS3 with no UI kit. The interface is in Ukrainian, has light and dark themes and a mobile layout, and a one-click demo account with six months of realistic data.

![Dashboard](screenshots/dashboard.png)

## Features

- **Accounts.** Cash, debit and credit cards, savings, each in its own currency (UAH, USD, EUR, PLN, GBP, CHF). Balances are computed from operations, so they can never drift. Archived accounts keep their history.
- **Operations.** Income, expenses and transfers, including transfers between currencies with both amounts recorded. Filters, search, sorting and server-side paging. The quick-add modal opens with focus on the amount and remembers recent categories.
- **Multi-currency.** NBU exchange rates are loaded by a background service; totals are converted to the user's base currency at the rate of each operation's date.
- **Budgets.** Monthly limits per expense category with live progress, a warning from 80% and an overrun state above 100%.
- **Recurring payments.** Weekly or monthly templates booked automatically. Idempotent (restarts never duplicate an operation), missed runs are caught up, and "the 31st" falls on the last day of shorter months.
- **Analytics.** Income, expenses and cash flow for any period, spending structure by category (donut), daily or monthly dynamics (bars or lines), top-5 expenses. Transfers are excluded from income and expenses.
- **CSV import & export.** Excel-friendly export (UTF-8 with BOM, `;` separator, formula-injection safe). Two-step import with a per-row error preview, duplicate detection and an all-or-nothing commit; Windows-1251 bank exports are read too.
- **Security.** Short-lived JWT access tokens kept in memory only, rotating refresh tokens in an `httpOnly` cookie with reuse detection, PBKDF2 password hashes, rate limiting on auth endpoints.
- **Accessible UI.** Light and dark themes, mobile layout with bottom navigation, focus trapping in modals, `Esc` to close, labelled fields, and table equivalents for every chart.

## Screenshots

### Analytics

![Analytics](screenshots/analytics.png)

### Dark theme

![Analytics in the dark theme](screenshots/analytics-dark.png)

### Operations

![Operations with filters](screenshots/transactions.png)

### Quick add

![Quick-add modal](screenshots/quick-add.png)

### Budgets

![Budgets](screenshots/budgets.png)

### Mobile

<img src="screenshots/mobile-dashboard.png" alt="Mobile dashboard" width="300">

## How it works

```mermaid
flowchart LR
    subgraph Browser
        SPA["React SPA (TypeScript)<br/>(Vite, CSS Modules, SVG charts)"]
    end
    subgraph web["web: nginx"]
        Static["static files"]
        Proxy["/api → proxy"]
    end
    subgraph api["api: ASP.NET Core (.NET 10)"]
        Controllers --> Services
        Services --> EF["EF Core<br/>(CRUD, migrations)"]
        Services --> Dapper["Dapper<br/>(analytics, balances)"]
        Jobs["BackgroundService:<br/>NBU rates, recurring payments"]
    end
    DB[("PostgreSQL 18")]
    NBU["bank.gov.ua"]

    SPA --> Static
    SPA -- "JSON + refresh cookie" --> Proxy --> Controllers
    EF --> DB
    Dapper --> DB
    Jobs --> DB
    Jobs --> NBU
```

The API follows a layered design: `Controllers → Services → Repositories / DbContext`, with `DTOs`, FluentValidation validators and a dependency-free `Domain` folder for pure logic (currency conversion, recurrence schedule, budget progress, CSV parsing). Errors are returned as `ProblemDetails` (RFC 9457); the OpenAPI document is served at `/openapi/v1.json` and Swagger UI at `/swagger`. nginx serves the SPA and proxies `/api` from the same origin, so the refresh cookie stays first-party and `SameSite=Strict` works.

### Money and balances

- Amounts are `NUMERIC(18,2)` and always positive; the operation type gives the direction (`CHECK (amount > 0)`).
- A transfer is one row with `account_id → to_account_id` and both `amount` and `to_amount`, so a currency exchange keeps the real bank rate. A `CHECK` makes sure a transfer has a target account and no category, and income or expense the opposite.
- The balance of an account is `initial_balance + incoming − outgoing`, computed in SQL. There is no balance column to fall out of sync or to race on.
- Operation dates are `date`, not timestamps, so month boundaries for budgets never shift with time zones.

### Exchange rates

All rates are stored as `X → UAH`, the way the National Bank of Ukraine publishes them. A cross rate (EUR → USD) goes through the hryvnia. The same rule exists twice, in C# and as the SQL function `convert_amount()` used by aggregate queries, and an integration test checks that both agree.

### Data isolation

EF Core applies a global query filter on `user_id`. Dapper queries bypass it, so each one filters by `user_id` explicitly, and every analytics endpoint has a test proving that one user cannot see another's data. Composite foreign keys `(id, user_id)` stop the database from storing a reference to another user's account or category.

### Database schema

```mermaid
erDiagram
    users ||--|| user_settings : has
    users ||--o{ refresh_tokens : has
    users ||--o{ accounts : owns
    users ||--o{ categories : owns
    users ||--o{ transactions : owns
    users ||--o{ budgets : owns
    users ||--o{ recurring_templates : owns
    accounts ||--o{ transactions : "account_id / to_account_id"
    categories ||--o{ transactions : categorizes
    categories ||--o{ budgets : limits
    accounts ||--o{ recurring_templates : charges
    categories ||--o{ recurring_templates : categorizes
    recurring_templates |o--o{ transactions : books

    users { uuid id PK; text email UK; text password_hash; timestamptz created_at }
    user_settings { uuid user_id PK,FK; text base_currency; text time_zone; text date_format; text theme }
    refresh_tokens { uuid id PK; uuid user_id FK; text token_hash UK; uuid family_id; timestamptz expires_at; timestamptz revoked_at }
    accounts { uuid id PK; uuid user_id FK; text name; text type; char3 currency; numeric initial_balance; bool is_archived }
    categories { uuid id PK; uuid user_id FK; text name; text type; text icon; text color; bool is_archived }
    transactions { uuid id PK; uuid user_id FK; text type; uuid account_id FK; uuid to_account_id FK; uuid category_id FK; numeric amount; numeric to_amount; date date; text description; uuid recurring_template_id FK; date occurrence_date }
    budgets { uuid id PK; uuid user_id FK; uuid category_id FK; numeric amount; timestamptz closed_at }
    recurring_templates { uuid id PK; uuid user_id FK; text type; uuid account_id FK; uuid category_id FK; numeric amount; text frequency; date start_date; date next_run_date; bool is_active }
    exchange_rates { date date PK; text from_currency PK; text to_currency PK; numeric rate; text source }
```

A unique index on `(recurring_template_id, occurrence_date)` together with `INSERT … ON CONFLICT DO NOTHING` makes recurring booking idempotent, even when the background service and the "run now" button race.

## Run

### Docker

Requires Docker with Compose v2.

```powershell
docker compose up --build
```

| Service | Address |
|---|---|
| App (nginx + SPA) | http://localhost:8080 |
| API directly, Swagger UI | http://localhost:5080/swagger |
| PostgreSQL | `localhost:5433`, database / user / password `finance` |

Migrations run and the demo account is created on start-up. The defaults are for local use only: copy `.env.example` to `.env` to set `JWT_SIGNING_KEY` (32+ bytes), `POSTGRES_PASSWORD` and `SEED_DEMO`.

### Demo account

| Email | Password |
|---|---|
| `demo@finance.local` | `Demo1234` |

The login page shows a **«Увійти в демо»** (log in to demo) button when the server runs with `Seed__Demo=true`. The seed creates four accounts in UAH and USD, about 200 operations over the last six months, five recurring payments booked by the real recurring processor, four budgets and fallback USD/EUR rates for when the NBU is unreachable. It is idempotent and relative to today, so the demo always shows the latest half-year.

### Local development

Requires .NET SDK 10, Node.js 24 and Docker (for the database and integration tests).

```powershell
docker compose up -d db
```

```powershell
cd backend; dotnet run --project src/Finance.Api --launch-profile http
```

```powershell
cd frontend; npm ci; npm run dev
```

The frontend runs at http://localhost:5173 and proxies `/api` to `localhost:5080`. In Development the API takes the JWT key from `appsettings.Development.json`.

New migration (`dotnet-ef` is a local tool from the manifest):

```powershell
cd backend; dotnet tool restore; dotnet ef migrations add <Name> -p src/Finance.Api -o Data/Migrations
```

## Deploy

The repository is ready for [Render](https://render.com) through the [`render.yaml`](render.yaml) Blueprint: managed PostgreSQL, the API and the web container.

1. Render Dashboard → **New → Blueprint** → pick this repository. Render creates `finance-db`, `finance-api` and `finance-web` and generates `Jwt__SigningKey`.
2. After the first deploy, open `finance-web` → Environment, set `API_UPSTREAM` to the public API address (for example `https://finance-api.onrender.com`) and redeploy.

The API accepts both an Npgsql connection string and a `postgres://user:pass@host:port/db` URL. Any host that runs two containers (`backend/Dockerfile`, `frontend/Dockerfile`) and PostgreSQL works the same way: the API needs `ConnectionStrings__Default`, `Jwt__SigningKey`, `Database__MigrateOnStartup=true` and `Seed__Demo`, the web container needs `API_UPSTREAM`.

The API trusts `X-Forwarded-For` only from private networks (the compose network, platform load balancers), so rate limits apply per real client rather than per proxy. If your host's proxies use public addresses, list them in `ForwardedHeaders__TrustedNetworks__0`, `__1`, … (CIDR).

## Project layout

```
backend/
  src/Finance.Api/
    Controllers/          REST endpoints
    Services/             business logic, transactions
    Repositories/         EF Core and Dapper data access
    Data/                 DbContext, entity configurations, migrations, demo seed
    Domain/               pure logic: currencies, budgets, recurrence, CSV
    BackgroundJobs/       NBU rate sync, recurring payments
    Auth/                 JWT, refresh tokens, rate limiting
  tests/
    Finance.UnitTests/         pure logic and validators
    Finance.IntegrationTests/  API against real PostgreSQL (Testcontainers)
frontend/
  src/api/                typed API client (token refresh) and DTO types
  src/auth/  src/theme/   session and theme contexts
  src/components/         layout, UI primitives, SVG charts, transaction forms
  src/pages/              Dashboard, Operations, Budgets, Analytics, Accounts, ...
  src/styles/             design tokens (CSS custom properties)
screenshots/              images used in this README
docker-compose.yml        db + api + web
render.yaml               Render Blueprint
.github/workflows/ci.yml  CI
```

## Tests

```powershell
cd backend; dotnet test
```

```powershell
cd frontend; npm run lint; npm test; npm run build
```

- **Backend unit tests** (xUnit v3, no mocks) cover the refresh-token policy, currency conversion, budget progress, the recurrence schedule (the 31st, leap February, catching up), CSV reading and writing, and validators.
- **Integration tests** run the API through `WebApplicationFactory` against a real PostgreSQL in Testcontainers, so Docker must be running. They cover auth and token rotation, balances and transfers, user isolation on every endpoint including Dapper analytics, budgets and the dashboard, recurring idempotency, CSV import and export, and the demo seed.
- **Frontend tests** (Vitest + React Testing Library) cover the API client, the operation form, modals, the login page, CSV import, recurring templates, charts and formatting.

GitHub Actions runs `dotnet format --verify-no-changes`, the build and all backend tests, then `npm ci`, lint, tests and the production build of the frontend (which type-checks with `tsc -b` first) on every pull request and push to `main` and `dev`.
