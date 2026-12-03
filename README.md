# Finance — облік особистих фінансів і бюджетів

Вебзастосунок для обліку доходів і витрат у кількох валютах. Має бюджети з прогресом, регулярні платежі, аналітику на чистому SQL та імпорт і експорт CSV. Це портфоліо-проєкт рівня production-ready MVP. Повний план — у [`Docs/project-plan.md`](Docs/project-plan.md), а відхилення від нього з причинами — у [`Docs/decisions.md`](Docs/decisions.md).

| Огляд | Аналітика |
|---|---|
| ![Дашборд](Docs/screenshots/dashboard.jpg) | ![Аналітика](Docs/screenshots/analytics.jpg) |
| **Темна тема** | **Бюджети** |
| ![Аналітика, темна тема](Docs/screenshots/analytics-dark.jpg) | ![Бюджети, темна тема](Docs/screenshots/budgets-dark.jpg) |

<img src="Docs/screenshots/mobile-dashboard.jpg" alt="Мобільна версія" width="240">

## Можливості

- **Рахунки** у різних валютах (UAH, USD, EUR, PLN, GBP, CHF). Баланс не зберігається, а обчислюється з операцій. Рахунки можна архівувати.
- **Операції**: доходи, витрати й перекази між рахунками, зокрема з різною валютою. Є фільтри, пошук, сортування й пагінація. Модалка швидкого додавання пам'ятає останні категорії.
- **Категорії** з іконками й кольорами. Категорію з операціями можна заархівувати або перенести її операції в іншу.
- **Мультивалютність**: курси НБУ завантажуються фоновим сервісом. Суми конвертуються в базову валюту за курсом на дату операції.
- **Бюджети** на місяць для категорій витрат. Статус «попередження» вмикається від 80%, «перевищено» — понад 100%.
- **Регулярні платежі** (щотижня або щомісяця) створюються фоновим сервісом. Повторні запуски не дублюють операцій, пропущені дні наздоганяються, а платіж «31 числа» в коротких місяцях припадає на останній день.
- **Аналітика**: дохід, витрати й cash flow, структура по категоріях (donut), динаміка по днях або місяцях (стовпці чи лінії), топ-5 витрат. Перекази в ці показники не входять.
- **CSV**: експорт відфільтрованих операцій для Excel (UTF-8 з BOM, роздільник `;`). Імпорт іде у два кроки: попередній перегляд із помилками по рядках і позначками ймовірних дублікатів, потім імпорт обраних рядків однією транзакцією.
- **Інтерфейс**: світла й темна тема, адаптивна верстка з нижньою навігацією на мобільних, доступність (фокус у модалках, `Esc`, підписи полів, таблиці-дублікати графіків для скрінрідерів).

## Архітектура

```mermaid
flowchart LR
    subgraph Browser
        SPA["React SPA<br/>(Vite, CSS Modules, SVG-графіки)"]
    end
    subgraph web["web: nginx"]
        Static["статичні файли"]
        Proxy["/api → проксі"]
    end
    subgraph api["api: ASP.NET Core (.NET 10)"]
        Controllers --> Services
        Services --> EF["EF Core<br/>(CRUD, міграції)"]
        Services --> Dapper["Dapper<br/>(аналітика, баланси)"]
        Jobs["BackgroundService:<br/>курси НБУ, регулярні платежі"]
    end
    DB[("PostgreSQL 17")]
    NBU["bank.gov.ua"]

    SPA --> Static
    SPA -- "JSON + refresh-cookie" --> Proxy --> Controllers
    EF --> DB
    Dapper --> DB
    Jobs --> DB
    Jobs --> NBU
```

- **Бекенд** (`backend/src/Finance.Api`) має шари `Controllers → Services → Repositories / DbContext`, а також `Entities`, `DTOs`, `Validators` (FluentValidation) і `Domain`. У `Domain` лежить чиста логіка без залежностей: конвертація валют, розклад регулярних платежів, прогрес бюджету, парсинг CSV. Помилки повертаються як `ProblemDetails` (RFC 9457). OpenAPI-специфікація доступна на `/openapi/v1.json`, Swagger UI — на `/swagger`.
- **Аутентифікація**:
  - access-токен JWT живе 15 хв і на фронтенді зберігається лише в пам'яті;
  - refresh-токен живе 14 днів у cookie `httpOnly; Secure; SameSite=Strict`, у БД зберігається тільки його SHA-256-хеш;
  - при кожному оновленні токен ротується, а повторне використання старого відкликає всю сесію;
  - паролі хешуються через PBKDF2 (`PasswordHasher`), на `/api/auth/*` діє rate limiting.
- **Ізоляція користувачів**: EF Core має global query filter за `user_id`. Кожен Dapper-запит фільтрує за `user_id` явно, і для кожного аналітичного ендпоінту є тест ізоляції. Складені зовнішні ключі `(id, user_id)` не дають базі зберегти посилання на рахунок чи категорію іншого користувача.
- **Фронтенд** (`frontend/`) — React 19 і React Router без UI-бібліотек. Стилі — CSS Modules плюс CSS-змінні дизайн-системи (`src/styles/global.css`). Графіки — власні SVG-компоненти. API-клієнт сам оновлює токен і об'єднує паралельні оновлення в один запит.
- **Один origin**: nginx віддає SPA і проксіює `/api` на бекенд, тож cookie лишається first-party, а `SameSite=Strict` працює.

### Схема бази даних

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
    refresh_tokens { uuid id PK; uuid user_id FK; text token_hash UK; uuid family_id; timestamptz expires_at; timestamptz revoked_at; xid xmin }
    accounts { uuid id PK; uuid user_id FK; text name; text type; char3 currency; numeric initial_balance; bool is_archived }
    categories { uuid id PK; uuid user_id FK; text name; text type; text icon; text color; bool is_archived }
    transactions { uuid id PK; uuid user_id FK; text type; uuid account_id FK; uuid to_account_id FK; uuid category_id FK; numeric amount; numeric to_amount; date date; text description; uuid recurring_template_id FK; date occurrence_date }
    budgets { uuid id PK; uuid user_id FK; uuid category_id FK; numeric amount; timestamptz closed_at }
    recurring_templates { uuid id PK; uuid user_id FK; text type; uuid account_id FK; uuid category_id FK; numeric amount; text frequency; date start_date; date next_run_date; bool is_active }
    exchange_rates { date date PK; text from_currency PK; text to_currency PK; numeric rate; text source }
```

**Ключові обмеження:**
- `CHECK`:
  - сума більша за нуль;
  - у переказу є рахунок отримувача й немає категорії, у доходу чи витрати — навпаки;
  - перекази лише між різними рахунками.
- Унікальні індекси:
  - один відкритий бюджет на категорію;
  - `(recurring_template_id, occurrence_date)`, щоб регулярний платіж не дублювався.
- Індекси під фільтри `(user_id, date)`.
- SQL-функція `convert_amount()` конвертує суми в агрегатах через гривню як базу (див. `decisions.md`, п. 1).

## Запуск

### Docker (усе одною командою)

Потрібен Docker з Compose v2.

```powershell
docker compose up --build
```

| Сервіс | Адреса |
|---|---|
| Застосунок (nginx + SPA) | http://localhost:8080 |
| API напряму, Swagger UI | http://localhost:5080/swagger |
| PostgreSQL | `localhost:5433`, БД/користувач/пароль `finance` |

Під час старту застосовуються міграції й створюється демо-акаунт. Значення за замовчуванням підходять лише для локального запуску. Щоб їх змінити, скопіюйте `.env.example` у `.env` і задайте `JWT_SIGNING_KEY` (32+ байти), `POSTGRES_PASSWORD` та `SEED_DEMO`.

### Демо-акаунт

| Email | Пароль |
|---|---|
| `demo@finance.local` | `Demo1234` |

Сторінка входу показує кнопку **«Увійти в демо»**, коли сервер запущено з `Seed__Demo=true`.

Сід створює:
- 4 рахунки в UAH і USD;
- близько 190 операцій за останні 6 місяців, включно з поточним;
- 5 регулярних платежів (зарплата, оренда, інтернет, Netflix, Spotify), які проводить справжній обробник регулярних операцій;
- 4 бюджети;
- резервні курси USD і EUR на випадок, коли НБУ недоступний.

Справжні курси НБУ ці резервні не перезаписують, а замінюють, щойно їх завантажить фоновий сервіс. Сід ідемпотентний: якщо демо-користувач уже існує, нічого не відбувається.

### Локальна розробка

Потрібні .NET SDK 10, Node.js 24 і Docker (для БД та інтеграційних тестів).

```powershell
docker compose up -d db
```

```powershell
cd backend; dotnet run --project src/Finance.Api --launch-profile http
```

```powershell
cd frontend; npm ci; npm run dev
```

Фронтенд працює на http://localhost:5173 і проксіює `/api` на `localhost:5080`. Бекенд у Development бере ключ JWT з `appsettings.Development.json`. Демо-дані в dev вмикаються змінною `Seed__Demo=true`.

Нова міграція (`dotnet-ef` — локальний інструмент із маніфесту):

```powershell
cd backend; dotnet tool restore; dotnet ef migrations add <Name> -p src/Finance.Api -o Data/Migrations
```

## Тести

```powershell
cd backend; dotnet test
```

```powershell
cd frontend; npm run lint; npm test; npm run build
```

- **Юніт-тести бекенду** (`tests/Finance.UnitTests`) покривають:
  - політику refresh-токенів;
  - конвертацію валют і прогрес бюджету;
  - розклад регулярних платежів (31-ше число, високосний лютий, наздоганяння);
  - CSV: читання, формати сум і дат, мапінг колонок, дублікати, запис, round-trip;
  - валідатори;
  - розбір connection string.
- **Інтеграційні тести** (`tests/Finance.IntegrationTests`) запускаються через `WebApplicationFactory` проти справжнього PostgreSQL у Testcontainers, тому потрібен запущений Docker. Вони покривають:
  - auth і ротацію токенів;
  - баланси й перекази;
  - ізоляцію користувачів у кожному ендпоінті, зокрема в Dapper-аналітиці;
  - бюджети й дашборд;
  - ідемпотентність регулярних платежів;
  - імпорт і експорт CSV;
  - демо-сид.
- **Фронтенд** (Vitest + React Testing Library) покриває:
  - API-клієнт (оновлення токена, помилки);
  - форму операції, модалки, сторінку входу;
  - модалку імпорту, форму регулярного платежу;
  - графіки та утиліти форматування.

CI (`.github/workflows/ci.yml`, GitHub Actions) на кожен PR і push у `main`/`dev` запускає `dotnet format --verify-no-changes`, збірку, юніт- та інтеграційні тести, а для фронтенду — `npm ci`, лінтер, тести й білд.

## Деплой

Репозиторій готовий до деплою на [Render](https://render.com) через Blueprint [`render.yaml`](render.yaml): керований PostgreSQL, API (Docker) і web (nginx, Docker). Живого деплою поки немає: його запускає власник репозиторію.

1. Запуште репозиторій на GitHub.
2. Render Dashboard → **New → Blueprint** → виберіть репозиторій. Render створить `finance-db`, `finance-api` і `finance-web` та згенерує `Jwt__SigningKey`.
3. Після першого деплою відкрийте `finance-web` → Environment і задайте `API_UPSTREAM` = публічна адреса API, наприклад `https://finance-api.onrender.com`. Потім зробіть redeploy.
4. Відкрийте адресу `finance-web`. Демо-акаунт створюється автоматично (`Seed__Demo=true`). Вимкніть його, якщо демо не потрібне.

Нотатки:
- API приймає і звичайний Npgsql connection string, і URL `postgres://user:pass@host:port/db`, який дають хостинги. Для URL за замовчуванням вмикається `SSL Mode=Require`.
- Те саме підходить для Fly.io чи Railway. Потрібні два контейнери (`backend/Dockerfile`, `frontend/Dockerfile`) і PostgreSQL. Змінні API: `ConnectionStrings__Default`, `Jwt__SigningKey`, `Database__MigrateOnStartup=true`, `Seed__Demo`. Змінна web: `API_UPSTREAM`.
- Безкоштовні інстанси Render засинають без трафіку, тож перший запит після паузи триває довше.

## Структура репозиторію

```
backend/
  src/Finance.Api/          ASP.NET Core API
    Controllers/ Services/ Repositories/ Data/ (DbContext, конфігурації, міграції, seed)
    Domain/                 чиста логіка: валюти, бюджети, регулярні платежі, CSV
    BackgroundJobs/         курси НБУ, регулярні платежі
  tests/Finance.UnitTests/ tests/Finance.IntegrationTests/
frontend/
  src/api/ auth/ data/      клієнт API, сесія, спільні довідники
  src/components/           layout, ui, charts, transactions
  src/pages/                сторінки
Docs/                       план, рішення, скріншоти
docker-compose.yml  render.yaml  .github/workflows/ci.yml
```
