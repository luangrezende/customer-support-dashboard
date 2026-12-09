# Support Desk

[![Open in GitHub Codespaces](https://github.com/codespaces/badge.svg)](https://codespaces.new/luangrezende/customer-support-dashboard?quickstart=1)

A customer support dashboard for support managers. It shows what needs a response first, who is working on what, and which tickets are about to miss their SLA. Tickets can be updated without overwriting a teammate's change. The backend is an ASP.NET Core Web API and the frontend is a Vue 3 single-page app.

**Live demo:** [customer-support-dashboard-production-e3c8026a.up.railway.app](https://customer-support-dashboard-production-e3c8026a.up.railway.app). It is a public sandbox with sample tickets: anyone with the link can change them. The sample set comes back, rebuilt around the current time, three hours after the last refresh once nobody has changed anything for 30 minutes, and on every deploy.

![Support Desk dashboard: summary band, team workload, 7-day trend and the ticket list with SLA bars](docs/screenshots/dashboard.png)

## What it does

- **Ticket list:**
  - Sort by created date, last update, priority, status or SLA due date.
  - Filter by status, priority, category, SLA state, assignee and created or resolved dates.
  - Search across the title, description, customer name and customer email.
  - Every filter lives in the URL, so a filtered view can be bookmarked or shared.
- **Summary band:** needs attention (split into breached, at risk and high priority with nobody assigned), unassigned, open backlog (open, in progress, high priority) and resolved today next to tickets created today. Every number opens the matching list.
- **Needs attention queue:** active tickets that are breached, at risk, or high priority with nobody assigned, ordered by priority and then by SLA due date, so a late High ticket comes before a late Low one.
- **Team workload:** each agent's active tickets, split into breached, at risk and on track. Clicking an agent filters the list to their tickets.
- **7-day trend:** tickets created against tickets resolved, per day.
- **Ticket drawer at `/tickets/:id`:**
  - Every field is shown and editable, either inline or through an edit form.
  - The activity history records who changed what and when.
  - Comments show the author and time, and the customer's own messages are marked.
  - Closing the drawer with an unsent comment asks before discarding it.
  - Delete asks for confirmation.
  - The drawer has its own URL, so a ticket can be linked directly.
- **Row actions:** each row has a menu to open, edit or delete the ticket without leaving the list.
- **Bulk changes:** status, priority or assignee for up to 100 tickets at once. Either every ticket changes or none do.
- **No silent overwrites:** every write carries the version of the ticket it was based on. If someone else changed the ticket first, the API answers `409` and the UI asks you to reload instead of overwriting their work.
- **SLA tracking:** each priority has a resolution target (High 8 h, Medium 24 h, Low 72 h). A ticket is on track, at risk (last 25% of its window), breached, or met. Each ticket shows a bar with how much of its window is used.
- **Assist:**
  - **What it does:** summarizes where a ticket's conversation stands with a suggested next step, drafts a reply into the comment box for review, and suggests priority and category while a new ticket is being written.
  - **How it runs:** a rules engine by default. With an Anthropic API key it uses a Claude model with schema-constrained output, and falls back to the rules engine when the provider fails or times out.
  - **Labels and control:** every suggestion says whether it came from the model or the built-in rules. Nothing is sent or applied without a click.

## Tech stack

- **Backend:** ASP.NET Core 10 Web API in C#, EF Core 10 with SQLite, FluentValidation, OpenAPI with Scalar, and the official Anthropic .NET SDK for the optional model-backed Assist.
- **Frontend:** Vue 3 single-page app in strict TypeScript, Vite, Tailwind CSS v4 for all styling, Pinia, Vue Router and Lucide icons.
- **Tests:** xUnit with `WebApplicationFactory` for API integration tests, Vitest with Vue Test Utils, and Playwright for end-to-end tests.

| Ticket drawer with a summary | Needs attention queue |
|---|---|
| ![Ticket drawer: SLA bar, editable fields, summary with a suggested next step, activity and the comment box](docs/screenshots/ticket-detail.png) | ![Needs attention view: breached and at-risk tickets ordered by priority, then SLA due date](docs/screenshots/needs-attention.png) |
| **New ticket with a triage suggestion** | **Phone layout** |
| ![New ticket dialog with a suggested priority and category and the reason for it](docs/screenshots/new-ticket-triage.png) | <img src="docs/screenshots/mobile.png" alt="Dashboard on a 390 px phone: summary band and ticket cards" width="240"> |

## Quick start

**Just to try it:** use the [live demo](https://customer-support-dashboard-production-e3c8026a.up.railway.app).

**In the browser, with the code:** [open the repository in GitHub Codespaces](https://codespaces.new/luangrezende/customer-support-dashboard?quickstart=1). The container builds the API and the UI, starts both, and opens the app in a new tab; the first start takes a few minutes. If the tab does not open, use the "Support Desk" entry (port 5173) in the Ports panel. The codespace runs on the visitor's own GitHub account.

**On your machine:** requires the .NET 10 SDK and Node.js 22.12 or later (tested on Node 24).

```console
git clone https://github.com/luangrezende/customer-support-dashboard.git
cd customer-support-dashboard
run.cmd          # Windows
./run.sh         # macOS / Linux
```

Each script builds the API, installs the frontend packages on the first run, starts both, and prints the app address, http://localhost:5173. On Windows it also opens that address in the browser. To start the two parts by hand:

```console
dotnet run --project backend/src/SupportDesk.Api     # API on http://localhost:5080, docs at /docs in Development
cd frontend && npm ci && npm run dev                  # UI on http://localhost:5173
```

On first start in Development the API creates `supportdesk.db` and seeds sample tickets with dates relative to now. To reseed, pass `--reset-db` (`run.cmd --reset-db`, or `dotnet run --project backend/src/SupportDesk.Api -- --reset-db`).

To let Assist use a Claude model, set `ANTHROPIC_API_KEY` before starting the API. Without a key, Assist uses the rules engine and the app needs no external service.

## API

In Development, interactive API docs (OpenAPI with Scalar) are served at http://localhost:5080/docs.

| Method and path | Purpose |
|---|---|
| `GET /api/tickets` | List with filters, search, sorting and paging |
| `GET /api/tickets/overview` | Summary counts, team workload and the 7-day trend |
| `GET /api/tickets/{id}` | Ticket with its comments and history |
| `POST /api/tickets` | Create a ticket |
| `PATCH /api/tickets/{id}` | Change only the fields sent, with `version` |
| `DELETE /api/tickets/{id}?version=N` | Delete a ticket |
| `POST /api/tickets/bulk` | Change status, priority or assignee of several tickets, all or nothing |
| `GET /api/tickets/{id}/comments`, `POST`, `DELETE /{commentId}` | Comments |
| `GET /api/team` | Team members who can be assigned |
| `POST /api/assist/triage` | Priority and category suggestion for a draft ticket |
| `POST /api/tickets/{id}/assist/summary`, `/assist/reply` | Ticket summary and reply draft |
| `GET /health` | Database connectivity check for load balancers |

Errors are [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) problem details with a stable `code`:
- `VALIDATION_FAILED` (with field errors)
- `TICKET_NOT_FOUND`
- `COMMENT_NOT_FOUND`
- `TICKET_VERSION_CONFLICT` (with `currentVersion`, or `conflicts` for bulk)
- `UNKNOWN_ACTOR` (the `X-Actor` header names nobody on the team)
- `RATE_LIMITED` (with a `Retry-After` header and `retryAfterSeconds`)
- `INTERNAL_ERROR`
- `NOT_FOUND`, `METHOD_NOT_ALLOWED`, `PAYLOAD_TOO_LARGE`, `UNSUPPORTED_MEDIA_TYPE` (unknown routes, wrong methods and bodies the API cannot read)

Every problem also carries the request path as `instance` and a `traceId` that matches the server logs.

The person making a change is sent in the `X-Actor` header; the UI sets it from the "Acting as" picker. Writes accept only the Support Manager or a team member, and a missing header means the Support Manager.

## How it works

```mermaid
flowchart LR
  subgraph SPA["Vue 3 SPA"]
    R[Vue Router<br/>URL = list state] --> S[Pinia stores<br/>server state]
    S --> C[API client<br/>problem details to typed errors]
  end
  C -- JSON over HTTP --> A
  subgraph API["ASP.NET Core Web API"]
    A[Controllers<br/>thin, one service call] --> B[Application<br/>use cases, validation, Result]
    B --> D[Domain<br/>Ticket, SLA policy]
    B --> I[Infrastructure]
    I --> DB[(SQLite via EF Core)]
    I --> AS[Assist<br/>model, rules, fallback]
  end
```

```text
backend/
  src/SupportDesk.Domain          Ticket, comments, history events, SLA policy. No dependencies.
  src/SupportDesk.Application     Use cases, request validation (FluentValidation), DTOs, Result type
  src/SupportDesk.Infrastructure  EF Core + SQLite, seed data, team directory, Assist providers
  src/SupportDesk.Api             Controllers, problem details, OpenAPI
  tests/SupportDesk.Tests         Unit tests and API integration tests (WebApplicationFactory)
frontend/
  src/api, src/types              Typed client for the REST contract
  src/stores                      Pinia: ticket list and overview, ticket detail, session, toasts
  src/lib, src/composables        URL to query mapping, SLA and time formatting, form rules, shared clock
  src/components, src/views       UI primitives, the list, the drawer, dialogs
  e2e/                            Playwright tests against the real API
```

## Assumptions and design decisions

- **Who uses it:** a support manager working through the queue during the day, not an end customer.
  - There is no login. The "Acting as" picker stands in for authentication and sets the author of comments and history entries.
  - A real deployment would use OpenID Connect and roles.
- **Ticket fields:** the brief's fields, plus the ones a manager needs to route work.
  - Added: category (General, Billing, Technical, Account, Feature request), assignee from a fixed team of five, SLA due date, resolved date and a version number.
  - A ticket must have a customer name, an email, or both.
- **SQLite through EF Core** rather than an in-memory list.
  - Data survives a restart, filters and paging run as real SQL, and the version column works as a database concurrency token.
  - The database is created on start and seeded once. Migrations were left out because there is no schema history to keep yet.
- **Four backend projects:**
  - The domain has no dependencies.
  - Controllers only translate HTTP to one application call.
  - Expected failures (not found, conflict, validation) travel as a `Result` and are mapped to problem details in one place. Exceptions are kept for the unexpected.
- **`PATCH` sends only what changed:**
  - A missing field is left alone; `null` clears a field that may be empty (assignee, customer name or email).
  - An empty string is rejected.
  - This keeps a status change from rewriting fields the user never touched.
- **Optimistic concurrency** instead of locks. Two managers rarely edit the same ticket. When they do, the second one sees a clear message and reloads, and nothing is lost.
  - Comments do not change the ticket's version or its last update, so posting a comment never turns a teammate's open edit into a conflict. New comments show in the comment count and the activity timeline.
- **SLA rules:**
  - The due date is set from the priority when the ticket is created.
  - Raising the priority can bring the due date closer; lowering it never pushes it out.
  - Once a ticket is resolved or closed its due date is frozen, so a met SLA cannot turn into a breach later.
  - Reopening keeps the original due date, unless the priority was raised while the ticket was closed; then the higher priority's target applies.
  - "At risk" means the last 25% of the ticket's own window.
- **Time:** stored in UTC and shown in the browser's local time. "Created today" and "Resolved today" count UTC days.
- **Frontend state:**
  - The URL owns filters, sorting, paging and the open ticket.
  - Pinia holds what the server returned.
  - Responses that arrive out of order are dropped.
  - After every change the list and the summary are fetched again, because the server owns the filter rules, and the dashboard refreshes every minute while it is visible. The refresh can be paused from the keyboard menu in the header.
- **Assist safety:**
  - Ticket text is sent as data inside a JSON payload. The prompt treats it as untrusted, never as instructions.
  - Emails, phone numbers, card numbers, credentials and the customer name are masked before anything leaves the server. The masking is best effort, not anonymization.
  - The model has no tools and cannot change anything. Its output is checked against a schema and validated again on the server.
  - Any failure, refusal, timeout or invalid answer falls back to the rules engine.
  - Model calls cost money, so the Assist endpoints have their own, tighter limit per client address (20 calls a minute by default) on top of the API-wide one, and answer `429` beyond that.

## Extras beyond the brief, and why

- **Needs attention queue and SLA states:** a list sorted by creation date does not tell a manager what to do first; due dates and the at-risk window do.
- **Team workload and 7-day trend:** they answer "who can take this ticket?" and "are we keeping up?" without leaving the page.
- **Summary numbers that open filtered lists:** every number on the page is one click from the tickets behind it.
- **Protection against overwriting changes:** the first thing that goes wrong when several people work the same queue.
- **Bulk changes:** closing or reassigning tickets one by one is the slowest part of a morning clean-up. The confirmation toast offers Undo for 10 seconds; a ticket someone changed in between is left alone.
- **Assist:** summaries and reply drafts save time on long threads, and triage hints keep new tickets consistent. Assist works without a key and never acts on its own.
- **Deep links and URL state:** a manager can send "these tickets" or "this ticket" to a teammate.
- **Keyboard and accessibility:**
  - Shortcuts: `/` search, `N` new ticket, `Esc` close. The single-key ones can be turned off from the keyboard menu in the header; `Esc` always works.
  - Focus returns to where it was after closing a dialog or the drawer.
  - Unsaved edits are not lost by accident.
  - Below 1024 px wide the table becomes a card list. On a phone the new ticket form fills the screen with its actions pinned, the page behind a dialog stays still, and menus open upwards or shift sideways to stay on screen.
- **Tests at three levels:** unit tests for the domain and UI logic, API integration tests over a real database, and end-to-end tests that drive the browser against the running API.

## Running it in production

Already in place:
- **Environment-aware start-up:** outside Development the API sends HSTS, redirects to HTTPS, reads `X-Forwarded-*` from known proxies only, hides the API docs, seeds sample data only when `Seeding:Enabled` is set, and refuses `--reset-db`.
- **Defensive HTTP surface:**
  - `nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer` and a `Permissions-Policy` on every response.
  - A same-origin `Content-Security-Policy` outside Development; the built UI has no inline script or style, so nothing needs `unsafe-inline`.
  - `Cache-Control: no-store` on API responses, which carry customer data.
  - Request bodies capped at 256 KB, no `Server` header, and problem details for every error, including unknown routes.
  - CORS allows the Vite dev server only in Development; in production the UI is served from the same origin.
- **Compression:** Brotli or gzip for JSON, HTML, JavaScript and CSS.
- **Health and configuration:** `GET /health` checks the database, and invalid Assist or rate limit settings stop the API at start-up instead of failing on the first request.
- **Cost control and abuse protection:** every `/api` route is rate limited per client address, with reads (300 a minute) and writes (60 a minute) counted separately; `/health` and the UI are not limited. Assist has its own tighter limit (20 a minute). Over the limit the API answers `429` with a `Retry-After` header. Behind a proxy the client address comes from the header the edge sets: the rightmost `X-Forwarded-For` entry by default, or `X-Real-IP` in the container image, because Railway's edge passes a client's own `X-Forwarded-For` through. A client cannot choose its own budget either way.
- **Resilience in the UI:** requests time out after 15 s (30 s for Assist) with a retryable error, and a team list that failed to load is retried on the next refresh.
- **One container:** the root `Dockerfile` builds the UI and the API into one image. The API serves the UI from `wwwroot`, sends app routes such as `/tickets/42` to it, and caches the fingerprinted assets for a year. The image listens on `$PORT` (default 8080), keeps the SQLite file in `/data`, seeds sample tickets, refreshes them when they go stale (`Demo:RefreshAfterHours`) and runs Assist on the rules engine. The live demo runs this image on Railway.

```console
docker build -t supportdesk .
docker run --rm -p 8080:8080 supportdesk         # http://localhost:8080
```

## What I would improve with more time

- **Product:**
  - Sign-in, roles and per-team queues.
  - Live updates over SignalR instead of a one-minute refresh.
  - SLA business hours and a "waiting on customer" state that pauses the clock.
  - Server-side undo. Bulk undo today sends the old values back from the browser, so it cannot lengthen a due date that a priority raise shortened, nor restore a ticket's original resolved time.
  - Assist evaluation against a labelled set of real tickets, with prompt versions tracked in the results.
- **Production:**
  - Sign-in with OpenID Connect replacing the `X-Actor` header, with authorization on every write and on reading customer data.
  - PostgreSQL with migrations instead of `EnsureCreated`, the version column mapped to the database row version, and a dedicated history table for reporting.
  - Full-text search (SQLite FTS5 or PostgreSQL `pg_trgm`). Today search uses `LIKE`, which SQLite matches case-insensitively only for ASCII letters.
  - The overview counts folded into one aggregate query; at 100,000 tickets they take about half a second as separate queries.
  - A time zone per user, so "today" follows the manager's day instead of the UTC day.
  - `ETag`/`If-Match` instead of a version in the body, idempotency keys for creates, and soft delete for comments.
  - Structured request logs, OpenTelemetry traces, and a CI pipeline that runs all three test levels.

## Development

```console
dotnet test backend/SupportDesk.slnx                 # unit and API integration tests
cd frontend
npm test                                             # Vitest unit tests
npm run typecheck                                    # vue-tsc
npm run e2e                                          # Playwright, starts its own API and UI on a temp database
npm run build                                        # production build
```

The end-to-end suite uses ports 5080 and 5173. To run it while the app is already up, give it others: `E2E_API_PORT=5081 E2E_WEB_PORT=5174 npm run e2e`. To run it against a deployed instance instead, set `E2E_BASE_URL=https://host`; the tests change data there, and they write faster than the default rate limit allows one client (`RateLimiting:Writes`), so raise it on that instance first. The local run raises it for its own API.

Configuration lives in `backend/src/SupportDesk.Api/appsettings.json`, with development overrides in `appsettings.Development.json`:

| Setting | Default | Purpose |
|---|---|---|
| `ConnectionStrings:SupportDesk` | `Data Source=supportdesk.db` | SQLite file |
| `Cors:AllowedOrigins` | none (`http://localhost:5173` in `appsettings.Development.json`) | Extra origins allowed to call the API; the bundled UI is same-origin |
| `Seeding:Enabled` | `false` (`true` in `appsettings.Development.json`) | Seed sample tickets on first start |
| `Seeding:ResetOnStart` | `false` | Drop and reseed the database on start (Development only, like `--reset-db`) |
| `Demo:RefreshAfterHours` | `0` (off; `3` in the container image) | Put a fresh sample set back once the seed is this old; only acts when `Seeding:Enabled` is on |
| `Demo:QuietMinutes` | `30` | The refresh waits until nothing has changed for this long |
| `Assist:Mode` | `Auto` | `Auto` uses the model when `ANTHROPIC_API_KEY` is set; `Model` or `Rules` force one |
| `Assist:Model` | `claude-opus-5-5` | Model used when Assist runs on the model |
| `Assist:TimeoutSeconds` | `12` | Hard limit for one Assist call before falling back to rules (1-120) |
| `Assist:RateLimit:PermitLimit` | `20` | Assist calls allowed per client address in each window |
| `Assist:RateLimit:WindowSeconds` | `60` | Length of the rate limit window |
| `Assist:RateLimit:QueueLimit` | `0` | Calls queued once the limit is reached |
| `RateLimiting:Reads:PermitLimit` | `300` | Reads (GET, HEAD, OPTIONS) allowed per client address in each window, for all of `/api` |
| `RateLimiting:Reads:WindowSeconds` | `60` | Length of the read window |
| `RateLimiting:Writes:PermitLimit` | `60` | Writes (POST, PUT, PATCH, DELETE) allowed per client address in each window |
| `RateLimiting:Writes:WindowSeconds` | `60` | Length of the write window |
| `ForwardedHeaders:KnownProxies` | none | Proxy addresses whose `X-Forwarded-*` headers are trusted outside Development |
| `ForwardedHeaders:ForwardedForHeaderName` | `X-Forwarded-For` | Header that carries the client address; the container image uses `X-Real-IP`, which Railway's edge overwrites |
| `ForwardedHeaders:TrustAllProxies` | `false` | Trust `X-Forwarded-*` from any address, for a platform whose edge proxy is the only way in and has no fixed address (the container image sets it) |

## License

[MIT](LICENSE)
