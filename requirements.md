# Black Boxes — Requirements

This is the product contract for humans and coding agents. It states **what must be true**. `documentation/readme.md` states **how the current code is built** (projects, files, routes, collections, queues). Use both: this file for intent, invariants, and acceptance; the readme for the live implementation map.

**Status snapshot:** proof-of-concept beta. The job pipeline (Task → Job → queue → agent SSH on Kali → result/error) is real. Auth, user roles/permissions, target inventory, catalog sync, package install, and license enforcement are not.

---

## 1. How to use this document

### Audiences

| Audience | Use |
|-|-|
| Developers | Scope a change, write tests against acceptance criteria, know which gaps are still open. |
| Coding agents | Treat `INV-*` as hard constraints. Implement only `REQ-*` items in the assigned slice. Do not invent features that contradict an invariant. After a change, update **Status** here and the matching backlog checkbox in `documentation/readme.md`. |

### Status values

| Status | Meaning |
|-|-|
| `implemented` | Source, tests (where they exist), and UI/API match the requirement. |
| `partial` | Domain or CRUD exists; a required behavior is still missing. |
| `planned` | Required; not in the current solution. |
| `deferred` | Intentionally later; do not implement unless the task names it. |

### ID scheme

`REQ-<AREA>-<nnn>` for requirements. `INV-<nnn>` for invariants. Areas: `SYS` architecture, `BP` blueprints, `JOB` jobs, `AGT` agent, `Q` queue, `API` HTTP, `UI` web, `DB` persistence, `SCH` schedule, `PKG` packages, `LIC` licenses, `RPT` reports, `CR` crash reports, `USR` users, `CAT` catalog, `TGT` targets, `SEC` security, `OBS` observability, `DEV` developer/agent tooling, `NFR` non-functional.

IDs are stable. Do not renumber. Add new IDs at the end of an area.

### Agent working rules

1. Read this file and `documentation/readme.md` before scaffolding a project, endpoint, collection, queue, or domain type.
2. Never violate an `INV-*`. If a task conflicts with an invariant, stop and report it.
3. Prefer a vertical slice: `bb.domain` → `bb.db` → `bb.api` → `bb.test` → optional `bb.web`.
4. Add or extend tests in `bb.test` for every new behavior (MSTest + Moq; internals visible from `bb.db`, `bb.queue`, `bb.agent`, `bb.api`).
5. After finishing a requirement, set its **Status** here and check the matching item in the readme backlog in the same change.
6. When you add a field, route, collection, or queue, document it in `documentation/readme.md`.
7. Target framework is **.NET 10**. Nullable enabled. Implicit usings. Local containers run with **Docker Desktop** (`docker compose`); compose filenames stay `docker-compose*.yml`.

---

## 2. Product

### Goal

Black Boxes is an automated, distributed cybersecurity testing platform. Administrators define reusable screening **Tasks** (blueprints of **TaskSteps**). Creating a **Job** snapshots those steps into **JobSteps**, lets the operator set environment values for that run, and queues the job. Worker **agents** execute each `JobStep.Command` over SSH on a Kali host. Results and failures return through RabbitMQ into MongoDB for reporting.

### Actors

| Actor | Role |
|-|-|
| Superuser | Full `bb.web` / API access: configuration, users and roles, licenses, packages, catalog settings, plus everything an Administrator can do. Planned (P5). |
| Administrator | Task/TaskStep blueprints, schedules, all jobs/reports/crash reports. No core platform settings. Planned (P5). |
| User | Create jobs from existing blueprints; view own jobs, results, and reports. Planned (P5). |
| Agent process | `bb.agent` — consumes the `job` queue, executes steps on Kali, publishes result/error. Process identity, not a `UserRole`. |
| API | `bb.api` — persistence, job factory, schedule monitor, HTTP contract for the web app. |
| Catalog (future) | Remote internet feed of Task/TaskStep blueprints. |
| Coding agent / developer | Changes the solution using this contract + the readme. |

### In scope

- Blueprint authoring (Task / TaskStep) and job-create from those blueprints.
- Encrypted job queue, single-threaded agents, Kali SSH execution.
- Job status, results, errors, crash reports, generated reports.
- Packages and licenses as product records (install/enforce come later).
- Scheduling (once / daily / weekly).
- Admin Blazor UI.
- Remote catalog sync of blueprints (planned).
- Target inventory of hosts (planned).
- AuthN, user roles/permissions (RBAC), and hardening (planned).
- Local developer tooling so coding agents can verify UI and inspect data without remote MCP services (planned).

### Out of scope (current beta)

- Multi-threaded work inside one agent process (scale with more instances; later Kubernetes).
- Requeue of failed jobs (failed jobs stay failed).
- Showing or editing `Command` on job-create or job-detail UI.
- Rewriting already-created JobSteps when a TaskStep or catalog version changes.

---

## 3. Invariants

Agents and developers must preserve these. Tests and review should fail a change that breaks one.

| ID | Invariant |
|-|-|
| INV-001 | Task / TaskStep are **blueprints**. Job / JobStep are a **run snapshot**. Creating a job copies `StepNumber`, `TaskStepId`, `Title`, `Description`, `Command`, `OnFailureAction`, `RequeueCount`, and env defaults onto each JobStep. |
| INV-002 | The agent executes `JobStep.Command` from the queued Job. It does **not** re-read `TaskStep` at runtime. |
| INV-003 | Job-create UI (`/jobs/new`) and `GET /tasks/{taskId}/job-step-templates` never show, return, or accept `Command`. |
| INV-004 | `POST /jobs` must not apply a client-supplied `Command`. `JobFactory` always copies `Command` from the TaskStep. |
| INV-005 | Catalog or TaskStep edits change **future** jobs only. Existing JobSteps keep their snapshot, including `Command`. |
| INV-006 | Queue codec order is **serialize → compress (zstd, size-based) → encrypt (AES-256-GCM)**. Decode is the reverse. Headers: `x-zstd-level`, `x-encrypted`. |
| INV-007 | `bb.agent` is **single-threaded**: one job at a time per process. Concurrency is more agent instances, not threads inside one process. |
| INV-008 | Failed jobs are **acked, not requeued** (PoC policy). Status becomes `Failed`; a `JobError` and `CrashReport` are stored. |
| INV-009 | Domain types live in `bb.domain`; persistence in `bb.db`; transport in `bb.queue`; HTTP mapping in `bb.api` factories + `Program.cs`; UI in `bb.web`. |
| INV-010 | Solution projects in `bb.slnx`: `bb.api`, `bb.db`, `bb.domain`, `bb.agent`, `bb.queue`, `bb.test`, `bb.web`. Do not add `bb.kali`, `bb.db.server`, or `bb.queue.server` to the solution (those are container images). |
| INV-011 | Mongo database name is `bbdb` (override `MONGODB_DATABASE`). Domain `Id` / `TaskId` properties map to BSON element `id` (string Guids), not Mongo `_id`. |
| INV-012 | One local working copy per `TaskId` in `tasktable`. `Version` is updated in place when a newer catalog blueprint is applied. |
| INV-013 | All .NET projects target **.NET 10**. |
| INV-014 | Job status values are `Queued`, `Running`, `Succeeded`, `Failed`, `Cancelled`. New jobs start `Queued`. |
| INV-015 | Each user has exactly one `UserRole`: `Superuser`, `Administrator`, or `User`. Roles govern authorization only. No role, including Superuser, waives INV-001–INV-014. |

---

## 4. Current-state assessment

Evaluated against `documentation/readme.md` and the source in this repo (2026-04).

| Area | Assessment |
|-|-|
| Job pipeline | **Working.** `POST /jobs` snapshots steps, persists, publishes `job`. Agent SSH-executes, persists result/error, publishes `result`/`error`, acks. |
| Blueprint vs run UX | **Working.** Templates omit `Command`; factory copies it; job detail hides it. |
| CRUD API + Mongo tables | **Working** for Task, TaskStep, User, Job, JobResult, Package, License, Report, CrashReport, ScheduleTrigger. `JobError` is create/get only (no update/delete). |
| Admin UI | **Working** for Tasks, Jobs, Schedule, Packages, Reports, Crash reports, Settings (Update prototype + Users + Licenses). |
| Scheduling | **Working.** Monitor polls every 15s and enqueues due jobs. |
| Queue crypto | **Working.** AES-GCM after zstd; `BB_JOB_MESSAGE_KEY`; PoC fallback key when unset. |
| Packages | **Partial.** CRUD + UI. Agent does not install packages or use `InstallCommand` / `DefaultCommand` at runtime. |
| Licenses | **Partial.** CRUD + UI. Not checked when creating or running jobs. |
| Reports | **Working** as generated artifacts from job detail (`Json` / `Text` / `Html`). |
| Catalog (P6) | **Partial.** `Task.Version`, version lookup APIs, Settings Update panel. No remote I/O; download does not mutate Mongo. |
| Target inventory | **Missing.** |
| AuthN/AuthZ | **Missing.** API and web are open. `User` has no `Role` field. RBAC contract is in `documentation/readme.md` § User Roles and Permissions. |
| Job cancel | **Partial.** `JobStatus.Cancelled` exists; no API or UI to cancel a queued/running job. |
| Tests | **Partial.** Unit/table tests with Moq. No integration tests against live Mongo + RabbitMQ + API. `bb.web` has no automated tests. |
| Observability | **Missing.** Console/ILogger only; no correlation id from Job through agent results. |
| Kali / SSH | **Working for PoC.** Default `kaliuser`/`password`; host port `2222`. Not locked down. |
| Local developer tooling | **Partial.** Git and Docker Compose are local; automated browser verification is not configured. |

---

## 5. Architecture requirements

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-SYS-001 | The platform is a distributed stack: `bb.web` → HTTP → `bb.api` → MongoDB (`bb.db` / `bb.db.server`) and RabbitMQ (`bb.queue` / `bb.queue.server`) → `bb.agent` → SSH → `bb.kali`. | implemented | Compose files start this topology. Readme architecture diagram stays accurate. |
| REQ-SYS-002 | Shared contracts live in `bb.domain`. Queue helpers in `bb.queue`. Persistence helpers in `bb.db`. | implemented | Project references match the readme dependency graph. |
| REQ-SYS-003 | `docker-compose.yml` runs the full stack. `docker-compose.dev.yml` runs Mongo, RabbitMQ, and Kali for host debugging. | implemented | Dev compose publishes Mongo `27017`, RabbitMQ `5672`/`15672`, Kali SSH `2222` on localhost. |
| REQ-SYS-004 | Development environment uses **Docker Desktop** (`docker compose`). | implemented | Docs and agent conventions use Docker Desktop with Docker Compose; filenames remain `docker-compose*.yml`. |
| REQ-SYS-005 | Agent scale-out is multiple processes (later Kubernetes on demand), not in-process threads. | implemented (model) / planned (k8s) | Agent loop processes one job at a time. No k8s manifests required yet. |

Default host-debug surfaces:

| Surface | URL / port |
|-|-|
| `bb.api` | `http://localhost:5037` (Swagger in Development) |
| `bb.web` | `http://localhost:5038` |
| Compose API / web | `8080` / `8081` |
| MongoDB | `localhost:27017`, db `bbdb` |
| RabbitMQ AMQP / UI | `5672` / `http://localhost:15672` (`guest`/`guest`) |
| Kali SSH | `localhost:2222` (`kaliuser`/`password`); compose agent uses `bb-kali:22` |

---

## 6. Functional requirements

### 6.1 Blueprints (Task / TaskStep)

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-BP-001 | A Task is a reusable screening workflow with `TaskId`, `Title`, `Description`, `Version` (semver, default `1.0.0`), and ordered `Steps`. | implemented | Domain `bb.domain/tasks/Task.cs`; blank version normalizes to `1.0.0` on write/read. |
| REQ-BP-002 | A TaskStep is one security-test template: `TaskStepId`, `TaskId`, `StepNumber`, `Title`, `Description`, `Command`, `OnFailureAction`, `RequeueCount`, `EnvironmentVariables`. | implemented | `TaskStep.cs`; env type `EnvironmentVariable` in namespace `bb.domain`; `OnFailureEnum` descriptions via `EnumExtensions.GetDescription`. |
| REQ-BP-003 | Operators can create, read, update, and delete Tasks and TaskSteps in the admin Task UI, including `Command`, on-failure policy, requeue count, and env defaults. | implemented | Routes `/tasks`, `/tasks/new`, `/tasks/{taskId}`; API CRUD under `/tasks` and `/task-steps`. On-failure is a radio list of `OnFailureEnum` descriptions; `RequeueCount` is required when `LimitedRequeue` is selected. |
| REQ-BP-004 | `Version` supports catalog integrity: unique working copy per `TaskId`; lookups by id+version and by version. | implemented | `GET /tasks/{taskId}/versions/{version}`, `GET /tasks/by-version/{version}`; table indexes unique `taskId`, non-unique `version`. |
| REQ-BP-005 | Seed data includes a smoke Task and TaskStep that the PoC pipeline can run. | implemented | `init-mongo.js` task `5fceeff4-a1c1-4b8c-810f-2affc95bfc22`, step command `echo "blackbox-poc:$GREETING"`. |

### 6.2 Jobs

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-JOB-001 | Creating a job copies each TaskStep into a JobStep (INV-001) and sets status `Queued`. | implemented | `JobFactory.Create`; tests in `JobFactoryTests`. |
| REQ-JOB-002 | Job-create lets the user pick task, active user, optional job name, and **environment values only**. | implemented | `/jobs/new` + `JobStepTemplate` (no `Command`). |
| REQ-JOB-003 | `POST /jobs` persists the Job and publishes it to the `job` queue. | implemented | `JobTable.Create` then `JobManagement.AddJob`. |
| REQ-JOB-004 | `GET /jobs` lists jobs; `GET /jobs/{jobId}` returns the job plus latest `JobResult` and `JobError`. | implemented | `JobFactory.GetDetail`. |
| REQ-JOB-005 | Job-create API rejects a task with no steps. | implemented | `InvalidOperationException` → 400. |
| REQ-JOB-006 | Env overrides in `POST /jobs` are keyed by `TaskStepId` and merge over blueprint defaults (last value wins per name). | implemented | `MergeEnvironmentVariables`. |
| REQ-JOB-007 | Job list and detail UI show status; detail auto-refreshes while `Queued` or `Running`; detail shows step title/description/on-failure/env, stdout/stderr, and errors — not `Command`. | implemented | `/jobs`, `/jobs/{jobId}`. On-failure uses a read-only radio list of `OnFailureEnum` descriptions. |
| REQ-JOB-008 | Operators can cancel a queued or running job (`Cancelled`). | planned | No cancel endpoint or UI today; enum value exists only. |
| REQ-JOB-009 | Home page shows job and report counts and links to create a job / open reports. | implemented | `/`. |

### 6.3 Agent execution

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-AGT-001 | The agent polls the `job` queue (~1s idle), marks the job `Running`, executes steps in `StepNumber` order on Kali via SSH. | implemented | `bb.agent/Program.cs`, `JobProcessor`, `SshCommandExecutor`. |
| REQ-AGT-002 | Each step applies its environment variables to the remote shell, then runs `JobStep.Command`. Empty command fails the job. | implemented | `export NAME=value; command`; non-zero exit fails the job. |
| REQ-AGT-003 | On all steps exit 0: persist `JobResult` (per-step stdout/stderr/exit/timing), publish `result`, set job `Succeeded`, ack. | implemented | `JobProcessor` success path. |
| REQ-AGT-004 | On failure: persist `JobError`, publish `error`, set job `Failed`, write `CrashReport` (`Source=agent`), ack without requeue. | implemented | INV-008. |
| REQ-AGT-005 | SSH target is configurable: `KALI_HOST`, `KALI_PORT`, `KALI_USERNAME`, `KALI_PASSWORD`. | implemented | Host debug: `localhost:2222`. Compose: `bb-kali:22`. |
| REQ-AGT-006 | Kali image includes SSH and Metasploit; compose healthcheck waits for SSH. | implemented | `bb.kali/Dockerfile`, both compose files. |
| REQ-AGT-007 | Packages listed as active are installed/available on the agent before job steps that need them. | planned | `Package.InstallCommand` is stored only. |

### 6.4 Message broker

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-Q-001 | Queues `job`, `result`, and `error` exist and are used as named in the readme. | implemented | `bb.queue/setup.cs`. |
| REQ-Q-002 | Payloads are UTF-8 JSON, optionally zstd-compressed by size, then AES-256-GCM (`nonce \|\| ciphertext \|\| tag`). | implemented | Thresholds: &lt;2048 none; [2048,10240) l1; [10240,30720) l2; [30720,204800) l3; ≥204800 l6. |
| REQ-Q-003 | Encryption key is `BB_JOB_MESSAGE_KEY` (base64 32 bytes). Unset uses the documented PoC development key. `x-encrypted=true` on encode. Legacy plaintext still decodes when `x-encrypted` is false. | implemented | `JobMessageCodec`; tests in `JobMessageCodecTests`. |
| REQ-Q-004 | Changing queue payloads updates codec tests and keeps compress-then-encrypt order. | implemented (policy) | Agent convention; keep tests green. |

### 6.5 HTTP API

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-API-001 | Minimal APIs in `bb.api/Program.cs` with OpenAPI + Swagger UI in Development. | implemented | `launchUrl: swagger`; scratch file `bb.api/bb.api.http`. |
| REQ-API-002 | `GET /version` returns `1.0.0`. | implemented | |
| REQ-API-003 | Full CRUD as listed in the readme for tasks, task-steps, users, packages, licenses, schedules; jobs `GET`/`POST`; reports generate/list/get/download/delete; crash ingest/list/get/delete. | implemented | Missing-resource → 404; validation → 400 `{ error }`. |
| REQ-API-004 | `GET /tasks/{taskId}/job-step-templates` returns title, description, env defaults only (no `Command`). 404 if task missing. | implemented | INV-003. |
| REQ-API-005 | RabbitMQ host/credentials from `RABBITMQ_HOST` / `RABBITMQ_USERNAME` / `RABBITMQ_PASSWORD` (defaults localhost/guest/guest). | implemented | |
| REQ-API-006 | API is authenticated and authorized for all mutating routes (and for reads in non-dev). | planned | No `AddAuthentication` / `Authorize` in source. Authorization uses `User.Role` per the permission matrix in `documentation/readme.md` § User Roles and Permissions (`REQ-SEC-005`). Agent crash ingest and the schedule monitor stay process identities. |

Current route list is the source of truth in `documentation/readme.md` § HTTP API. Do not duplicate it here; when adding a route, update the readme and add or extend a `REQ-API-*` row if it is a new capability.

### 6.6 Persistence

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-DB-001 | Mongo connection from `ConnectionString` / `MONGODB_CONNECTION_STRING`, default `mongodb://localhost:27017`. Database `bbdb`. | implemented | `MongoService`. |
| REQ-DB-002 | Table classes provide the operations listed in the readme persistence table. | implemented | `JobErrorTable` has Create/GetAll/GetById/GetByJobId only. |
| REQ-DB-003 | Seed (`init-mongo.js`) creates users (unique email + id), smoke task/step, one package + license, empty job/result/error/report/crash/schedule collections, Guid strings lowercase. | implemented | |
| REQ-DB-004 | `IMongoDbBase<T>.GetAll()` returns `IReadOnlyList<T>`. | implemented | |

Collections: `usertable`, `tasktable`, `tasksteptable`, `jobtable`, `jobresulttable`, `joberrortable`, `packagetable`, `licensetable`, `reporttable`, `crashreporttable`, `scheduletriggertable`.

### 6.7 Web UI

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-UI-001 | `bb.web` is a Fluent UI Blazor Server admin app. Nav: Home, Tasks, Jobs, Schedule, Packages, Reports, Crash reports, Settings. Theme switcher remains. | implemented | `NavMenu.razor`. |
| REQ-UI-002 | HTTP access uses `BlackBoxApiClient`; base URL from `ApiUrl` (default `http://localhost:5037`; compose `http://bb-api:8080`). | implemented | |
| REQ-UI-003 | `/users` redirects to `/settings#users`; `/licenses` redirects to `/settings#licenses`. | implemented | |
| REQ-UI-004 | Schedule page: month calendar with scheduled days highlighted; day's jobs in time order; create Once/Daily/Weekly triggers. | implemented | `/schedules`. |
| REQ-UI-005 | UI changes that affect user-visible behavior are verified in a locally run browser (local Playwright automation when configured; until then, manual or equivalent). | planned (automation) | P4. No hosted browser or remote MCP dependency. |

### 6.8 Users

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-USR-001 | Users have `Id`, `FirstName`, `LastName`, `Email` (unique), `IsActive`, `CreatedAt`. | implemented | `Role` is REQ-USR-004 (planned). |
| REQ-USR-002 | Job create lists **active** users only. | implemented | `/jobs/new` filters `IsActive`. |
| REQ-USR-003 | Settings Users panel: create, list, activate/deactivate. | implemented | `/settings#users`. Role assignment is REQ-USR-007. |
| REQ-USR-004 | Each user has exactly one `UserRole`: `Superuser`, `Administrator`, or `User`. Default on create is `User`. Missing or blank Mongo values normalize to `User` on read/write. | planned | Domain `UserRole` enum + `User.Role`; same normalize-on-write pattern as `Task.Version`. INV-015. |
| REQ-USR-005 | Authorization follows the permission matrix in `documentation/readme.md` § User Roles and Permissions. User sees own jobs/results/reports (`Job.UserId`). Administrator operates blueprints, schedules, all jobs, reports, and crash reports. Superuser also manages users, roles, packages, licenses, and catalog settings. | planned | Requires AuthN (REQ-SEC-001) and enforcement (REQ-SEC-005). |
| REQ-USR-006 | Only a Superuser may create/update/delete users and assign roles. Refuse delete or demote when it would leave zero active Superusers. | planned | API 403 for non-Superuser user/role mutations. |
| REQ-USR-007 | Settings Users panel shows and edits `Role` (Superuser only once RBAC is enforced). | planned | `/settings#users`; create form includes role; grid shows role. |
| REQ-USR-008 | Seed users have roles: Alice `Superuser`, Bob `Administrator`, Charlie `User`. | planned | `bb.db.server/init-mongo.js`. |

### 6.9 Scheduling

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-SCH-001 | A `ScheduleTrigger` creates and enqueues a job when `NextRunAt` is reached. Fields as in `ScheduleTrigger.cs`. | implemented | |
| REQ-SCH-002 | Recurrence: Once (UTC fire time), Daily (time-of-day reused), Weekly (bitmask `ScheduleDays`). | implemented | `ScheduleCalculator`. |
| REQ-SCH-003 | `ScheduleMonitorService` in `bb.api` polls every 15 seconds, `GetDue(utcNow)`, `JobFactory.Create`. | implemented | Tests in `ScheduleMonitorTests`. |
| REQ-SCH-004 | After fire: Once clears `NextRunAt` and sets `IsEnabled=false`; Daily/Weekly advance `NextRunAt`. Disabled schedules are ignored. | implemented | |
| REQ-SCH-005 | Create/update validates that the referenced task and user exist. Empty `JobName` uses the task title. | implemented | `ScheduleTriggerFactory`. |

### 6.10 Packages

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-PKG-001 | Packages are named, versioned records with description, `InstallCommand`, `DefaultCommand`, `IsActive`. | implemented | CRUD + `/packages` UI. |
| REQ-PKG-002 | Active packages can be installed on agents via `InstallCommand`. | planned | Not wired to `bb.agent`. |

### 6.11 Licenses

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-LIC-001 | Licenses have unique `Key`, `ProductName`, optional `PackageId` / `AssignedUserId` / `ExpiresAt`, `IsActive`. | implemented | CRUD + Settings Licenses panel; create checks unique key and optional package/user. |
| REQ-LIC-002 | Job create / run is allowed only when a valid (active, unexpired) license covers the required product/package. | planned | No check in `JobFactory` or agent. |

### 6.12 Reports

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-RPT-001 | A report can be generated from a job (`POST /reports/generate`), stored (`Json`/`Text`/`Html`), listed, viewed, downloaded, deleted. | implemented | Content-type and filename from format; title sanitized for download. |
| REQ-RPT-002 | Reports UI: generate from job, list/download/delete, detail with summary + content. | implemented | `/reports`, `/reports/{reportId}`. |

### 6.13 Crash reports

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-CR-001 | Agents write a `CrashReport` on job failure (`Source=agent`, `JobId` set). | implemented | `JobProcessor`. |
| REQ-CR-002 | API accepts `POST /crash-reports` ingest (`Source` typically `api`). List/get/delete. | implemented | |
| REQ-CR-003 | Crash reports UI lists agent/API crashes and supports manual ingest. | implemented | `/crash-reports`. |

### 6.14 Remote catalog (P6)

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-CAT-001 | Tasks/TaskSteps remain a local Mongo working copy used by API and job-create. | implemented | INV-012. |
| REQ-CAT-002 | Settings Update panel: catalog URL, list installed task versions, check/download controls. | partial | Prototype only; check/download do not perform remote I/O or mutate Mongo. |
| REQ-CAT-003 | Define remote catalog source (URL/feed) and package format for Task + TaskStep (including `Command`, env defaults, `Version`). | planned | |
| REQ-CAT-004 | Sync downloads new blueprints and updates local rows when catalog `Version` is newer. | planned | Must honor INV-005 and INV-012. |
| REQ-CAT-005 | Settings Update panel shows real sync status / last update. | planned | |
| REQ-CAT-006 | Document catalog auth, trust, and rollback (pin/revert a blueprint version) in the readme when implemented. | planned | |

### 6.15 Target inventory (P3 remaining)

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-TGT-001 | The platform records identified and self-identified hosts (target inventory) that jobs can be aimed at. | planned | No domain type, collection, API, or UI exists. Shape is not specified yet; add domain first, then table/API/UI, and document in the readme. |

---

## 7. Non-functional, security, and tooling

### 7.1 Engineering

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-NFR-001 | All .NET projects target .NET 10, nullable enabled, implicit usings. | implemented | INV-013. |
| REQ-NFR-002 | `dotnet test bb.test/bb.test.csproj` is the default test command. | implemented | |
| REQ-NFR-003 | Integration tests cover API + Mongo + RabbitMQ (and agent execution with a fake or test Kali). | planned | Current tests mock Mongo collections. |
| REQ-NFR-004 | Constructor DI already used by factories/tables is the default pattern. | implemented (policy) | |
| REQ-OBS-001 | Structured logging with a correlation id from Job create through queue, agent, result/error, and crash report. | planned | |

### 7.2 Security and hardening (P5)

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-SEC-001 | AuthN for `bb.api` and `bb.web` (identity / session). Inactive users cannot authenticate. | planned | No `AddAuthentication` in source. Identity is the prerequisite for REQ-SEC-005. |
| REQ-SEC-002 | Non-dev Kali image does not use default `kaliuser`/`password`; SSH is locked down. | planned | PoC defaults remain for local compose. |
| REQ-SEC-003 | Production must not fall back to the PoC `BB_JOB_MESSAGE_KEY` development key. | planned | Codec still falls back when unset. |
| REQ-SEC-004 | Empty `bb.engine/` is gone and unreferenced. | implemented | Deleted. |
| REQ-SEC-005 | `bb.api` and `bb.web` enforce `User.Role` per the permission matrix. Disallowed API calls return 401 (unauthenticated) or 403 (authenticated, wrong role or not owner). `bb.web` hides disallowed nav and actions. Superuser cannot waive `INV-*`. Agent ingest (`POST /crash-reports`) and `ScheduleMonitorService` stay process identities. | planned | Depends on REQ-SEC-001 and REQ-USR-004–REQ-USR-007. |

### 7.3 Local developer / agentic tooling (P4)

Development workflows must run locally and must not depend on remote MCP servers or hosted tool services. Use local command-line tools, VS Code workspace access, locally installed browser automation, and Docker Desktop containers where needed. External services are outside this tooling requirement.

| ID | Requirement | Status | Acceptance |
|-|-|-|-|
| REQ-DEV-001 | Browser verification of `bb.web` uses locally run Playwright automation and a locally installed browser. | planned | Schedule calendar, CRUD pages, regressions after UI changes; no Playwright MCP or hosted browser. |
| REQ-DEV-002 | Repository inspection and version-control workflows use local Git and workspace tools. | implemented | Diff, status, history, and local branches are available without GitHub MCP. |
| REQ-DEV-003 | MongoDB inspection uses the local MongoDB container and a read-only shell/session against `mongodb://localhost:27017/bbdb`. | planned | Collection, schedule, and job inspection requires only the local Compose stack. |
| REQ-DEV-004 | Filesystem and documentation lookup use the local workspace and checked-in documentation. | implemented | No filesystem MCP or hosted docs-fetch service is required. |
| REQ-DEV-005 | Local developer-tool setup and commands are documented in `documentation/readme.md`. | implemented | No remote MCP configuration, tokens, or service credentials are required. |
| REQ-DEV-006 | This requirements file and the readme stay the dual source of truth for coding agents (contract vs implementation map). | implemented | Cross-links at the top of both files. |

---

## 8. Suggested delivery order

Work remaining, in the order the readme already uses. Implement as vertical slices. Do not start a later slice unless the task says so.

| Priority | Theme | Requirement IDs |
|-|-|-|
| P3 remaining | Target inventory | REQ-TGT-001 |
| P4 | Local developer tooling | REQ-DEV-001 … REQ-DEV-005, REQ-UI-005 |
| P5 | Hardening | REQ-API-006, REQ-SEC-001 … REQ-SEC-003, REQ-SEC-005, REQ-USR-004 … REQ-USR-008, REQ-NFR-003, REQ-OBS-001 |
| P6 | Remote catalog | REQ-CAT-003 … REQ-CAT-006 (complete REQ-CAT-002) |
| Adjacent gaps | Cancel jobs; package install; license enforcement | REQ-JOB-008, REQ-AGT-007, REQ-PKG-002, REQ-LIC-002 |

P0–P2 and most of P3 are already `implemented` (see §4).

---

## 9. Verification (agents)

Before declaring a slice done:

1. `dotnet test bb.test/bb.test.csproj`
2. If UI changed: exercise the flow in a locally run browser (local Playwright automation when REQ-DEV-001 is done; otherwise manual or equivalent). Check every route that shares the state you touched.
3. If you added a domain field, collection, queue, or route: update `documentation/readme.md` in the same change.
4. Set the matching `REQ-*` **Status** in this file and check the readme backlog item.
5. Confirm no `INV-*` is broken (especially INV-001–INV-008 for job/command/queue work, INV-015 for roles).

Local run:

```bash
docker compose -f docker-compose.dev.yml up -d
dotnet test bb.test/bb.test.csproj
```

Host agent → Kali: `KALI_HOST=localhost`, `KALI_PORT=2222`.

---

## 10. Change protocol

| Change | Update |
|-|-|
| New/changed behavior | This file (`REQ-*` status or new ID) **and** `documentation/readme.md` |
| New file/route/collection/queue only | Readme key-source / API / persistence tables |
| Backlog completion | Readme checkbox + this file status |
| New invariant | Add `INV-*` here; mention in readme conventions if agents must see it on every change |

`documentation/readme.md` remains the working map. This file remains the contract. Neither replaces the other.
