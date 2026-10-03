# Black Boxes — Agentic Development Guide

This document is the working map for humans and coding agents. Prefer this file over assumptions when changing behavior. Expand it when you add a project, endpoint, collection, queue, or domain type.

## Project Overview

Black Boxes is an automated, distributed cybersecurity testing platform. An admin site and API define reusable security **Tasks**, enqueue **Jobs** onto RabbitMQ, and worker **agents** execute those jobs against targets using Kali Linux / Metasploit tooling. Results and failures are intended to flow back through dedicated queues into MongoDB for reporting.

Target framework for all .NET projects: **.NET 10**.

Solution file: `bb.slnx` (includes `bb.api`, `bb.db`, `bb.domain`, `bb.agent`, `bb.queue`, `bb.test`, `bb.web` — not `bb.kali`, `bb.db.server`, or `bb.queue.server`).

## Architecture (current)

```text
bb.web (Blazor FluentUI)
    │  HTTP
    ▼
bb.api (Minimal API + OpenAPI)
    │                │
    │ MongoDB        │ RabbitMQ publish (job)
    ▼                ▼
bb.db ──► bb.db.server     bb.queue ──► bb.queue.server
(bbdb)                     (queues: job, result, error)
                                 │
                                 ▼ consume job
                            bb.agent ──SSH──► bb.kali
                                 │
                                 ├── persist JobResult / JobError
                                 └── publish result / error queues
```

Shared contracts live in `bb.domain`. Queue transport helpers live in `bb.queue`. Persistence helpers live in `bb.db`.

### Project dependencies

```text
bb.domain          (no project refs)
bb.db          → bb.domain
bb.queue       → bb.domain, bb.db
bb.api         → bb.domain, bb.db, bb.queue
bb.agent       → bb.domain, bb.db, bb.queue (+ SSH.NET)
bb.web         → bb.domain
bb.test        → bb.db, bb.queue, bb.agent  (pulls bb.domain transitively)
```

## Terms / Projects

| Project | Path | Role | Status |
|-|-|-|-|
| `bb.web` | `bb.web/` | Admin Blazor Server app (Fluent UI). Creates jobs, reads results, produces reports. | Tasks / Jobs / Users / Packages / Licenses / Reports / Crash reports + `BlackBoxApiClient` via `ApiUrl`. |
| `bb.api` | `bb.api/` | HTTP API for tasks, users, jobs, packages, licenses, reports, crash reports. | Full CRUD for tasks/task-steps/users/packages/licenses; jobs `GET`/`POST`; report generate/download; crash ingest. |
| `bb.db` | `bb.db/` | MongoDB access layer (`MongoService` + table classes). | Full CRUD for Task/TaskStep/User/Job/JobResult/Package/License/Report/CrashReport; JobError create/get. |
| `bb.domain` | `bb.domain/` | Shared domain records (Tasks, Jobs, Users, Packages, Licenses, Reports, CrashReports, Queue metadata). Docs historically called this `bb.db.domain`; the real project name is `bb.domain`. | Includes `JobStatus`, `JobResult`, `JobError`, `JobStepResult`, `ReportFormat`. |
| `bb.agent` | `bb.agent/` | Worker that pulls Jobs from the `job` queue and executes steps. Single-threaded by design: scale out with more agent instances later (Kubernetes on demand). Proof-of-concept beta today. | Resolves TaskSteps, runs commands over SSH to Kali, persists + publishes results/errors, writes `CrashReport` on failure. |
| `bb.kali` | `bb.kali/` | Kali Linux image with Metasploit and SSH. | Wired into `docker-compose.yml` and `docker-compose.dev.yml` (SSH on port 22 / host `2222`). |
| `bb.queue` | `bb.queue/` | RabbitMQ manager, job encode/decode, publish/consume helpers. | Job/result/error publish helpers; AES-GCM encryption after zstd. |
| `bb.queue.server` | `bb.queue.server/` | RabbitMQ 3.13 management Dockerfile. | Working. |
| `bb.db.server` | `bb.db.server/` | MongoDB 7 Dockerfile + `init-mongo.js` seed data. | Seeds users/tasks/steps + empty job collections. |
| `bb.test` | `bb.test/` | MSTest unit tests for queue + DB tables. | Codec, JobManagement, RabbitMqManager, tables, JobProcessor. |

Infrastructure compose files:

| File | Use |
|-|-|
| `docker-compose.yml` | Full stack: Mongo, RabbitMQ, Kali, API, web, agent. |
| `docker-compose.dev.yml` | Host-debug deps: Mongo (`27017`), RabbitMQ (`5672` / `15672`), Kali SSH (`2222`). |

## Key source files

| Area | Files |
|-|-|
| Domain | `bb.domain/tasks/Task.cs`, `TaskStep.cs`, `EnvironmentalVariable.cs`; `bb.domain/queue-jobs/Job.cs`, `JobStatus.cs`, `JobStep.cs`, `JobResult.cs`, `JobError.cs`, `JobStepResult.cs`; `bb.domain/User.cs`; `bb.domain/queue/Queue.cs` |
| Persistence | `bb.db/MongoService.cs`; `TaskTable.cs`, `TaskStepTable.cs`, `UserTable.cs`, `JobTable.cs`, `JobResultTable.cs`, `JobErrorTable.cs` |
| Queue | `bb.queue/RabbitMqManager.cs`, `JobManagement.cs`, `ResultManagement.cs`, `ErrorManagement.cs`, `JobMessageCodec.cs`, `JobDelivery.cs`, `setup.cs` |
| API | `bb.api/Program.cs`; `JobFactory.cs`, `CreateJobRequest.cs`, `TaskFactory.cs`, `TaskStepFactory.cs`, `UserFactory.cs` |
| Web | `bb.web/Program.cs`; `Services/BlackBoxApiClient.cs`, `Services/ApiModels.cs`; pages under `Components/Pages/{Tasks,Jobs,Users,Packages,Licenses,Reports,CrashReports}` |
| Agent | `bb.agent/Program.cs`, `JobProcessor.cs`, `SshCommandExecutor.cs`, `ICommandExecutor.cs` |
| Seed / infra | `bb.db.server/init-mongo.js`; `docker-compose.yml`; `docker-compose.dev.yml` |
| Tests | `bb.test/JobManagementTests.cs`, `JobMessageCodecTests.cs`, `JobProcessorTests.cs`, `JobTableTests.cs`, `RabbitMqManagerTests.cs`, `TaskTableTests.cs`, `TaskStepTableTests.cs`, `UserTableTests.cs` |

## Domain Model (from source)

Namespace: `bb.domain`.

### Task (blueprint)

Source: `bb.domain/tasks/Task.cs`

| Field | Type | Notes |
|-|-|-|
| `TaskId` | `Guid` | Required. Unique task definition id. |
| `Title` | `string` | Required. |
| `Description` | `string` | Defaults to empty. |
| `Steps` | `List<TaskStep>` | Template steps for jobs created from this task. |

Mongo collection: `tasktable` (via `TaskTable`).

### TaskStep (command template)

Source: `bb.domain/tasks/TaskStep.cs`

| Field | Type | Notes |
|-|-|-|
| `TaskStepId` | `Guid` | Required. |
| `TaskId` | `Guid` | Parent task. |
| `StepNumber` | `int` | Order within the task. |
| `Title` | `string` | Required. |
| `Description` | `string` | Defaults to empty. |
| `Command` | `string` | Shell / tool command template. |
| `EnvironmentVariables` | `List<EnvironmentVariable>` | Defaults / placeholders for the command. |

Mongo collection: `tasksteptable` (via `TaskStepTable`).

### EnvironmentVariable

Source: `bb.domain/tasks/EnvironmentalVariable.cs` (filename spelling differs from type name).

| Field | Type |
|-|-|
| `Name` | `string` |
| `Value` | `string` |

### Job (queued work unit)

Source: `bb.domain/queue-jobs/Job.cs`

Serialized as JSON, optionally zstd-compressed, then AES-GCM encrypted. Transit headers: `x-zstd-level`, `x-encrypted`.

| Field | Type | Notes |
|-|-|-|
| `Id` | `Guid` | Job instance id. |
| `Name` | `string` | Display / log name. |
| `CreatedAt` | `DateTime` | Creation timestamp. |
| `TaskId` | `Guid` | Source task blueprint. |
| `UserId` | `Guid` | Who kicked it off. |
| `Status` | `JobStatus` | `Queued` / `Running` / `Succeeded` / `Failed` / `Cancelled`. Defaults to `Queued`. |
| `Steps` | `List<JobStep>` | Concrete parameterized steps. |

Mongo collection: `jobtable` (via `JobTable`).

### JobStep (parameterized execution step)

Source: `bb.domain/queue-jobs/JobStep.cs`

| Field | Type | Notes |
|-|-|-|
| `Id` | `Guid` | |
| `JobId` | `Guid` | Parent job. |
| `StepNumber` | `int` | |
| `TaskStepId` | `Guid` | Links back to the TaskStep template. |
| `EnvironmentVariables` | `List<EnvironmentVariable>` | Runtime values for this execution. |

### JobResult / JobStepResult / JobError

Sources: `bb.domain/queue-jobs/JobResult.cs`, `JobStepResult.cs`, `JobError.cs`

| Type | Key fields | Collection / queue |
|-|-|-|
| `JobResult` | `Id`, `JobId`, `CompletedAt`, `Status`, `Steps` | `jobresulttable` + `result` queue |
| `JobStepResult` | `JobStepId`, `StepNumber`, `ExitCode`, `Stdout`, `Stderr`, `StartedAt`, `CompletedAt` | Embedded in `JobResult` |
| `JobError` | `Id`, `JobId`, `FailedAt`, `Message`, `StackTrace?`, `StepNumber?` | `joberrortable` + `error` queue |

### User

Source: `bb.domain/User.cs`

| Field | Type |
|-|-|
| `Id` | `Guid` |
| `FirstName` | `string` |
| `LastName` | `string` |
| `Email` | `string` |
| `IsActive` | `bool` |
| `CreatedAt` | `DateTime` |

Mongo collection: `usertable` (via `UserTable`). Seed index: unique on `email`.

### Package

Source: `bb.domain/Package.cs`

| Field | Type | Notes |
|-|-|-|
| `Id` | `Guid` | |
| `Name` | `string` | Required. |
| `Version` | `string` | Defaults to `1.0.0`. |
| `Description` | `string` | |
| `InstallCommand` | `string` | Agent install hook (still SSH command string for now). |
| `DefaultCommand` | `string` | Optional default run command. |
| `IsActive` | `bool` | |
| `CreatedAt` | `DateTime` | |

Mongo collection: `packagetable` (via `PackageTable`).

### License

Source: `bb.domain/License.cs`

| Field | Type | Notes |
|-|-|-|
| `Id` | `Guid` | |
| `Key` | `string` | Unique entitlement key. |
| `ProductName` | `string` | |
| `PackageId` | `Guid?` | Optional linked package. |
| `AssignedUserId` | `Guid?` | Optional assignee. |
| `ExpiresAt` | `DateTime?` | |
| `IsActive` | `bool` | |
| `CreatedAt` | `DateTime` | |

Mongo collection: `licensetable` (via `LicenseTable`).

### Report

Source: `bb.domain/Report.cs`

| Field | Type | Notes |
|-|-|-|
| `Id` | `Guid` | |
| `Title` | `string` | |
| `JobId` | `Guid?` | Source job when generated from job detail. |
| `GeneratedByUserId` | `Guid?` | |
| `Format` | `ReportFormat` | `Json` / `Text` / `Html`. |
| `Summary` | `string` | Short status line. |
| `Content` | `string` | Full downloadable body. |
| `GeneratedAt` | `DateTime` | |

Mongo collection: `reporttable` (via `ReportTable`). Generate via `POST /reports/generate`.

### CrashReport

Source: `bb.domain/CrashReport.cs`

| Field | Type | Notes |
|-|-|-|
| `Id` | `Guid` | |
| `JobId` | `Guid?` | Set when failure is tied to a job. |
| `AgentHost` | `string` | |
| `Message` | `string` | Required. |
| `StackTrace` | `string?` | |
| `Source` | `string` | `agent` or `api` (ingest). |
| `OccurredAt` | `DateTime` | |
| `ReceivedAt` | `DateTime` | |

Mongo collection: `crashreporttable` (via `CrashReportTable`). Agents write on job failure; API accepts `POST /crash-reports`.

### Queue (management metadata)

Source: `bb.domain/queue/Queue.cs`

Used when listing queues via the RabbitMQ HTTP management API.

| Field | Type | Notes |
|-|-|-|
| `Name` | `string` | |
| `MessagesReady` | `int` | |
| `ConsumersCount` | `int` | |
| `Status` enum | `Closed` / `Working` / `Waiting` | Defined on the type; not populated by current list path. |

## Message Broker

Configured queues (`bb.queue/setup.cs`):

| Queue | Purpose | Implemented? |
|-|-|-|
| `job` | Outbound work for agents (`JobManagement.JobQueueName`) | Publish + poll get/ack/nack |
| `result` | Successful job payloads (`ResultManagement`) | Publish (+ optional get) |
| `error` | Failed job payloads (`ErrorManagement`) | Publish (+ optional get) |

Codec rules (`JobMessageCodec`):

| UTF-8 JSON size | Compression |
|-|-|
| `< 2048` | none |
| `[2048, 10240)` | zstd level 1 |
| `[10240, 30720)` | zstd level 2 |
| `[30720, 204800)` | zstd level 3 |
| `>= 204800` | zstd level 6 |

Order must stay **serialize → compress → encrypt**. Encryption is **AES-256-GCM** (`nonce || ciphertext || tag`). Key from `BB_JOB_MESSAGE_KEY` (base64 32 bytes); falls back to the documented PoC development key when unset. `x-encrypted` is set `true` on encode. Legacy plaintext bodies still decode when `x-encrypted` is false.

### Agent concurrency model

`bb.agent` runs as a **single thread** (one job at a time per process). That is intentional: concurrency comes from running **multiple agent instances**, not from multi-threaded work inside one process. The longer-term plan is to create agent instances on demand with **Kubernetes**. The current deployment is a **proof-of-concept beta**, so expect one agent process and horizontal scale-out later.

Agent behavior today (`bb.agent/Program.cs`):

1. Connect with `RABBITMQ_HOST` / `RABBITMQ_USERNAME` / `RABBITMQ_PASSWORD` (defaults `localhost` / `guest` / `guest`).
2. Connect to Kali over SSH (`KALI_HOST` / `KALI_PORT` / `KALI_USERNAME` / `KALI_PASSWORD`).
3. Ensure queues exist.
4. Poll `GetNextJob()` every 1s when idle.
5. `JobProcessor` marks the job `Running`, resolves each `TaskStep`, applies env vars, executes `Command` on Kali via SSH.
6. On success: persist `JobResult`, publish `result` queue, set status `Succeeded`, ack.
7. On failure: persist `JobError`, publish `error` queue, set status `Failed`, ack (no requeue for this PoC).

## HTTP API (implemented)

Base app: Minimal APIs in `bb.api/Program.cs`. Dev OpenAPI + Swagger UI enabled (`launchUrl: swagger`).

| Method | Route | Behavior |
|-|-|-|
| `GET` | `/version` | Returns `1.0.0` |
| `GET` | `/tasks` | All tasks via `TaskFactory` → `TaskTable.GetAll()` |
| `GET` | `/tasks/{taskId}` | Single task or 404 |
| `POST` | `/tasks` | Create task (assigns `TaskId` when empty) |
| `PUT` | `/tasks/{taskId}` | Replace task or 404 |
| `DELETE` | `/tasks/{taskId}` | Delete task or 404 |
| `GET` | `/task-steps` | All task steps via `TaskStepFactory` |
| `GET` | `/task-steps/{taskStepId}` | Single task step or 404 |
| `POST` | `/task-steps` | Create step (parent task must exist; assigns `TaskStepId` when empty) |
| `PUT` | `/task-steps/{taskStepId}` | Replace step or 404 |
| `DELETE` | `/task-steps/{taskStepId}` | Delete step or 404 |
| `GET` | `/users` | All users via `UserFactory` |
| `GET` | `/users/{userId}` | Single user or 404 |
| `POST` | `/users` | Create user (unique email; assigns `Id`/`CreatedAt` when empty) |
| `PUT` | `/users/{userId}` | Replace user or 404 |
| `DELETE` | `/users/{userId}` | Delete user or 404 |
| `GET` | `/jobs` | All jobs via `JobFactory` → `JobTable.GetAll()` |
| `GET` | `/jobs/{jobId}` | Job detail with latest `Result` and `Error`, or 404 |
| `POST` | `/jobs` | Build job from task + optional step env overrides, persist, enqueue |
| `GET` | `/packages` | All packages |
| `GET` | `/packages/{packageId}` | Single package or 404 |
| `POST` | `/packages` | Create package |
| `PUT` | `/packages/{packageId}` | Replace package or 404 |
| `DELETE` | `/packages/{packageId}` | Delete package or 404 |
| `GET` | `/licenses` | All licenses |
| `GET` | `/licenses/{licenseId}` | Single license or 404 |
| `POST` | `/licenses` | Create license (unique key; optional package/user checks) |
| `PUT` | `/licenses/{licenseId}` | Replace license or 404 |
| `DELETE` | `/licenses/{licenseId}` | Delete license or 404 |
| `GET` | `/reports` | All reports |
| `GET` | `/reports/{reportId}` | Single report or 404 |
| `POST` | `/reports/generate` | Build report content from job detail (`GenerateReportRequest`) |
| `GET` | `/reports/{reportId}/download` | Download report body as file |
| `DELETE` | `/reports/{reportId}` | Delete report or 404 |
| `GET` | `/crash-reports` | All crash reports |
| `GET` | `/crash-reports/{crashReportId}` | Single crash report or 404 |
| `POST` | `/crash-reports` | Ingest crash report |
| `DELETE` | `/crash-reports/{crashReportId}` | Delete crash report or 404 |

RabbitMQ host/credentials come from `RABBITMQ_HOST` / `RABBITMQ_USERNAME` / `RABBITMQ_PASSWORD`.

HTTP scratch file: `bb.api/bb.api.http` (host default `http://localhost:5037`).

## Persistence

Database name: `bbdb` (`MongoService.ResolveDatabaseName()`, override with `MONGODB_DATABASE`).  
Connection string: `ConnectionString` or `MONGODB_CONNECTION_STRING`, default `mongodb://localhost:27017`.

| Collection | Table class | Implemented | Missing |
|-|-|-|-|
| `usertable` | `UserTable` | `Create`, `GetAll`, `GetById`, `GetByEmail`, `Update`, `Delete` | — |
| `tasktable` | `TaskTable` | `Create`, `GetAll`, `GetById`, `Update`, `Delete` | — |
| `tasksteptable` | `TaskStepTable` | `Create`, `GetAll`, `GetById`, `Update`, `Delete` | — |
| `jobtable` | `JobTable` | `Create`, `GetAll`, `GetById`, `Update`, `UpdateStatus`, `Delete` | — |
| `jobresulttable` | `JobResultTable` | `Create`, `GetAll`, `GetById`, `GetByJobId`, `Update`, `Delete` | — |
| `joberrortable` | `JobErrorTable` | `Create`, `GetAll`, `GetById`, `GetByJobId` | — |
| `packagetable` | `PackageTable` | `Create`, `GetAll`, `GetById`, `Update`, `Delete` | — |
| `licensetable` | `LicenseTable` | `Create`, `GetAll`, `GetById`, `GetByKey`, `Update`, `Delete` | — |
| `reporttable` | `ReportTable` | `Create`, `GetAll`, `GetById`, `GetByJobId`, `Update`, `Delete` | — |
| `crashreporttable` | `CrashReportTable` | `Create`, `GetAll`, `GetById`, `GetByJobId`, `Update`, `Delete` | — |

Seed data (`bb.db.server/init-mongo.js`): 3 sample users with lowercase `id` values, 1 smoke task (`5fceeff4-a1c1-4b8c-810f-2affc95bfc22`), 1 task step with command `echo "blackbox-poc:$GREETING"`, 1 package + 1 license, empty job/result/error/report/crash collections.

`IMongoDbBase<T>.GetAll()` returns `IReadOnlyList<T>` and matches the table implementations.

## Web UI

`bb.web` is a Fluent UI Blazor Server admin app. Theme switcher remains. Nav: Home, Tasks, Jobs, Packages, Licenses, Reports, Crash reports, Users.

| Route | Page | Behavior |
|-|-|-|
| `/` | Home | Counts from API + quick links |
| `/tasks` | Task list | List tasks; open editor |
| `/tasks/new`, `/tasks/{taskId}` | Task editor | Create/update/delete task; manage TaskSteps + env vars |
| `/jobs` | Job list | List jobs by created time |
| `/jobs/new` | Create job | Pick task + active user, override step env, enqueue |
| `/jobs/{jobId}` | Job detail | Status, steps, result stdout/stderr, error; auto-refresh while queued/running |
| `/packages` | Packages | List/create/activate/delete packages |
| `/licenses` | Licenses | List/create/activate/delete licenses |
| `/reports` | Reports | Generate from job; list/download/delete |
| `/reports/{reportId}` | Report detail | Summary + full content |
| `/crash-reports` | Crash reports | List agent/API crashes; manual ingest |
| `/users` | Users | List users; create; activate/deactivate via switch |

HTTP access goes through `bb.web.Services.BlackBoxApiClient` (`AddHttpClient`). Base URL from config/env `ApiUrl` (appsettings default `http://localhost:5037`; compose `http://bb-api:8080`). Project references `bb.domain` for shared records.

## Conventions for agents

- Use **.NET 10**, nullable enabled, implicit usings.
- Keep domain types in `bb.domain`; persistence in `bb.db`; transport in `bb.queue`; HTTP mapping in `bb.api` factories + `Program.cs` endpoints.
- Prefer constructor DI already used by factories/tables.
- Add or extend tests in `bb.test` for every new feature (MSTest + Moq patterns already present).
- Internals are visible to `bb.test` from `bb.db`, `bb.queue`, and `bb.agent`.
- Extend packages/licenses/reports/crash-report schemas in `bb.domain` first, then tables/API/UI.
- When changing queue payloads, update codec tests and keep compress-then-encrypt order.
- Local infra: `docker compose -f docker-compose.dev.yml up -d` then run API/agent/web from the host debugger. For host agent → Kali use `KALI_HOST=localhost` and `KALI_PORT=2222`.
- After finishing a backlog item, check it off in this file in the same change and document any new field, route, collection, or queue.

## Local run (quick)

```bash
# Dependencies only (recommended while coding)
docker compose -f docker-compose.dev.yml up -d

# Full containerized stack
docker compose up -d --build

# Tests
dotnet test bb.test/bb.test.csproj
```

| Surface | Host debug | Compose |
|-|-|-|
| `bb.api` | `http://localhost:5037` (Swagger) | `http://localhost:8080` |
| `bb.web` | `http://localhost:5038` | `http://localhost:8081` |
| RabbitMQ AMQP | `localhost:5672` | published `5672` |
| RabbitMQ UI | `http://localhost:15672` (`guest`/`guest`) | same |
| MongoDB | `localhost:27017`, db `bbdb` | same |
| Kali SSH | `localhost:2222` (`kaliuser`/`password`) | `bb-kali:22` |

## Suggested next vertical slice

P0–P3 product models are in place (packages/licenses/reports/crash reports). Next useful slice is auth, then scheduling and target inventory.

## Todo — elements to create

Prioritized backlog derived from the overview docs vs what the source actually implements. Check items off in PRs and update this list.

### P0 — Make the job pipeline real

- [x] Add `Job.Status` (and related enums: queued / running / succeeded / failed / cancelled) to `bb.domain` and document it here.
- [x] Add domain types for `JobResult` / `JobError` (or equivalent) used on the `result` and `error` queues.
- [x] Implement real encryption in `JobMessageCodec.Encrypt` / `Decrypt` (keep compress → encrypt order; set `x-encrypted` correctly).
- [x] API: `POST /jobs` (create Job from Task + parameters, persist if needed, `JobManagement.AddJob`).
- [x] API: `GET /jobs`, `GET /jobs/{id}` with status/results.
- [x] Agent: expand `JobProcessor` to resolve each `JobStep`, apply env vars, and execute `TaskStep.Command`.
- [x] Agent: publish outcomes to `result` / `error` queues; ack only after successful handoff.
- [x] Wire agent execution against `bb.kali` (SSH). Add `bb.kali` to compose with healthchecks.
- [x] Persist job run state + results in Mongo (`jobtable` / `jobresulttable` / `joberrortable`) with table classes + tests.

### P1 — Complete CRUD and API surface

- [x] Implement `Create` / `Update` / `Delete` on `TaskTable`, `TaskStepTable`, `UserTable`.
- [x] Implement `UserTable.GetById`.
- [x] Fix `IMongoDbBase<T>` so `GetAll` returns `IReadOnlyList<T>` (or drop the broken explicit implementations).
- [x] Remove or replace unused `IMongoDbFactory` (`davek.dev.todo` namespace).
- [x] Make `MongoService` read `ConnectionString` / database name from configuration or env (compose already passes `ConnectionString`).
- [x] Make `bb.api` RabbitMQ host/credentials configurable.
- [x] Expose TaskStep and User endpoints (`GET/POST/PUT/DELETE`) via existing factories.
- [x] Seed Guids for users in `init-mongo.js` to match `User.Id`.
- [x] Put `EnvironmentVariable` and `Queue` into `namespace bb.domain`.

### P2 — Admin website

- [x] Replace template Counter/Weather pages with Black Boxes navigation.
- [x] HTTP client to `bb.api` using `ApiUrl` (add to appsettings + compose).
- [x] Pages: Task list/detail/editor (including TaskSteps + env vars).
- [x] Pages: create Job from Task, monitor Job status, view results.
- [x] Pages: Users (list/activate).
- [x] Pages: Reports (once report model exists).

### P3 — Product features named in the original overview

- [x] Packages model + API + UI (what can be installed/run on agents).
- [x] Licenses model + API + UI.
- [x] Reports generation/storage/download.
- [x] Crash report intake from agents (`error` queue → API/DB → UI). — agent writes `CrashReport` on job failure; API ingest + UI list.
- [ ] Scheduling / daily automated runs (overview goal).
- [ ] Target inventory (identified / self-identified hosts).

### P4 — Hardening and cleanup

- [x] Decide fate of empty `bb.engine/` (delete or rebuild). — deleted; no longer referenced.
- [ ] Align `.continue/rules/readme.md` with real paths (`bb.db`, not `bb.api.db`).
- [ ] AuthN/AuthZ for `bb.api` and `bb.web`.
- [ ] Replace Kali image default credentials / lock down SSH for non-dev use.
- [x] Agent tests for `JobProcessor` once execution exists.
- [ ] Integration tests for API + Mongo + RabbitMQ.
- [ ] Observability: structured logging, correlation id from Job through agent results.

## Working agreement

1. Read this file before scaffolding new projects or endpoints.
2. After implementing a backlog item, mark it done here in the same change.
3. When you add a domain field, collection, queue, or route, document it in the matching section above.
4. Prefer small vertical slices (domain → db → api → test → optional UI) over large unfinished layers.
