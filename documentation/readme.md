# Black Boxes — Agentic Development Guide

This document is the working map for humans and coding agents. Prefer this file over assumptions when changing behavior. Expand it when you add a project, endpoint, collection, queue, or domain type.

## Project Overview

Black Boxes is an automated, distributed cybersecurity testing platform. An admin site and API define reusable security **Tasks**, enqueue **Jobs** onto RabbitMQ, and worker **agents** execute those jobs against targets using Kali Linux / Metasploit tooling. Results and failures are intended to flow back through dedicated queues into MongoDB for reporting.

Target framework for all .NET projects: **.NET 10**.

Solution file: `bb.slnx` (includes `bb.api`, `bb.db`, `bb.domain`, `bb.agent`, `bb.queue`, `bb.test`, `bb.web` — not `bb.kali`, `bb.db.server`, `bb.queue.server`, or the empty `bb.engine` tree).

## Architecture (current)

```text
bb.web (Blazor FluentUI)
    │  HTTP
    ▼
bb.api (Minimal API + OpenAPI)
    │                │
    │ MongoDB        │ RabbitMQ publish (intended)
    ▼                ▼
bb.db ──► bb.db.server     bb.queue ──► bb.queue.server
(bbdb)                     (queues: job, result, error)
                                 │
                                 ▼ consume
                            bb.agent ──► (future) bb.kali
                                 │
                                 ▼ write results (intended)
                               bb.db
```

Shared contracts live in `bb.domain`. Queue transport helpers live in `bb.queue`. Persistence helpers live in `bb.db`.

### Project dependencies

```text
bb.domain          (no project refs)
bb.db          → bb.domain
bb.queue       → bb.domain, bb.db
bb.api         → bb.domain, bb.db, bb.queue
bb.agent       → bb.domain, bb.db, bb.queue
bb.web         → (none of the bb.* libraries yet)
bb.test        → bb.db, bb.queue  (pulls bb.domain transitively)
```

## Terms / Projects

| Project | Path | Role | Status |
|-|-|-|-|
| `bb.web` | `bb.web/` | Admin Blazor Server app (Fluent UI). Creates jobs, reads results, produces reports. | Scaffold only (template Home/Counter/Weather). No API client or domain pages yet. |
| `bb.api` | `bb.api/` | HTTP API for tasks, users, jobs, packages, licenses, reports, crash reports. | Partial: `GET /version`, `GET /tasks`, `GET /tasks/{taskId}`. |
| `bb.db` | `bb.db/` | MongoDB access layer (`MongoService` + table classes). | Read paths for Task/TaskStep/User; Create/Update/Delete mostly unimplemented. |
| `bb.domain` | `bb.domain/` | Shared domain records (Tasks, Jobs, Users, Queue metadata). Docs historically called this `bb.db.domain`; the real project name is `bb.domain`. | Core records exist; Job status / result types missing. |
| `bb.agent` | `bb.agent/` | Worker that pulls Jobs from the `job` queue and executes steps. Single-threaded by design: scale out with more agent instances later (Kubernetes on demand). Proof-of-concept beta today. | Polling loop works; `JobProcessor` only logs the job. |
| `bb.kali` | `bb.kali/` | Kali Linux image with Metasploit and SSH. | Dockerfile exists; **not** wired into `docker-compose.yml`. |
| `bb.queue` | `bb.queue/` | RabbitMQ manager, job encode/decode, publish/consume helpers. | Job queue path implemented; encryption stubbed; `result`/`error` unused. |
| `bb.queue.server` | `bb.queue.server/` | RabbitMQ 3.13 management Dockerfile. | Working. |
| `bb.db.server` | `bb.db.server/` | MongoDB 7 Dockerfile + `init-mongo.js` seed data. | Working (seed is minimal). |
| `bb.test` | `bb.test/` | MSTest unit tests for queue + DB tables. | Covers codec, JobManagement, RabbitMqManager, table reads. |
| `bb.engine` | `bb.engine/` | Leftover build artifacts only (no `.csproj` / source). | Abandoned; remove or revive intentionally. |

Infrastructure compose files:

| File | Use |
|-|-|
| `docker-compose.yml` | Full stack: Mongo, RabbitMQ, API, web, agent. |
| `docker-compose.dev.yml` | Host-debug deps only: Mongo (`27017`) + RabbitMQ (`5672` / `15672`). |

## Key source files

| Area | Files |
|-|-|
| Domain | `bb.domain/tasks/Task.cs`, `TaskStep.cs`, `EnvironmentalVariable.cs`; `bb.domain/queue-jobs/Job.cs`, `JobStep.cs`; `bb.domain/User.cs`; `bb.domain/queue/Queue.cs` |
| Persistence | `bb.db/MongoService.cs`; `TaskTable.cs`, `TaskStepTable.cs`, `UserTable.cs`; `bb.db/Interfaces/IMongoDbBase.cs` |
| Queue | `bb.queue/RabbitMqManager.cs`, `JobManagement.cs`, `JobMessageCodec.cs`, `JobDelivery.cs`, `setup.cs` |
| API | `bb.api/Program.cs`; `TaskFactory.cs`, `TaskStepFactory.cs`, `UserFactory.cs` |
| Agent | `bb.agent/Program.cs`, `JobProcessor.cs` |
| Seed / infra | `bb.db.server/init-mongo.js`; `docker-compose.yml`; `docker-compose.dev.yml` |
| Tests | `bb.test/JobManagementTests.cs`, `JobMessageCodecTests.cs`, `RabbitMqManagerTests.cs`, `TaskTableTests.cs`, `TaskStepTableTests.cs`, `UserTableTests.cs`, `RecordedMongoCollection.cs` |

## Domain Model (from source)

Namespace: `bb.domain` (except `EnvironmentVariable` and `Queue`, which currently lack an explicit namespace — fix when touching those files).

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

Serialized as JSON, optionally zstd-compressed, then encrypted (encryption currently a no-op). Transit headers: `x-zstd-level`, `x-encrypted`.

| Field | Type | Notes |
|-|-|-|
| `Id` | `Guid` | Job instance id. |
| `Name` | `string` | Display / log name. |
| `CreatedAt` | `DateTime` | Creation timestamp. |
| `TaskId` | `Guid` | Source task blueprint. |
| `UserId` | `Guid` | Who kicked it off. |
| `Steps` | `List<JobStep>` | Concrete parameterized steps. |

**Gap:** docs previously described a Job status field. The record has no `Status` yet.

### JobStep (parameterized execution step)

Source: `bb.domain/queue-jobs/JobStep.cs`

| Field | Type | Notes |
|-|-|-|
| `Id` | `Guid` | |
| `JobId` | `Guid` | Parent job. |
| `StepNumber` | `int` | |
| `TaskStepId` | `Guid` | Links back to the TaskStep template. |
| `EnvironmentVariables` | `List<EnvironmentVariable>` | Runtime values for this execution. |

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
| `result` | Successful / completed job payloads back to API/DB | Declared only |
| `error` | Failed job / crash payloads | Declared only |

Codec rules (`JobMessageCodec`):

| UTF-8 JSON size | Compression |
|-|-|
| `< 2048` | none |
| `[2048, 10240)` | zstd level 1 |
| `[10240, 30720)` | zstd level 2 |
| `[30720, 204800)` | zstd level 3 |
| `>= 204800` | zstd level 6 |

Order must stay **serialize → compress → encrypt**. `Encrypt` / `Decrypt` are stubs (`Encrypted` header currently forced false on encode).

### Agent concurrency model

`bb.agent` runs as a **single thread** (one job at a time per process). That is intentional: concurrency comes from running **multiple agent instances**, not from multi-threaded work inside one process. The longer-term plan is to create agent instances on demand with **Kubernetes**. The current deployment is a **proof-of-concept beta**, so expect one agent process and horizontal scale-out later.

Agent behavior today (`bb.agent/Program.cs`):

1. Connect with `RABBITMQ_HOST` / `RABBITMQ_USERNAME` / `RABBITMQ_PASSWORD` (defaults `localhost` / `guest` / `guest`).
2. Ensure queues exist.
3. Poll `GetNextJob()` every 1s when idle.
4. Call `JobProcessor.ProcessJob` (logs only).
5. Ack on success; Nack without requeue on failure.

## HTTP API (implemented)

Base app: Minimal APIs in `bb.api/Program.cs`. Dev OpenAPI + Swagger UI enabled (`launchUrl: swagger`).

| Method | Route | Behavior |
|-|-|-|
| `GET` | `/version` | Returns `1.0.0` |
| `GET` | `/tasks` | All tasks via `TaskFactory` → `TaskTable.GetAll()` |
| `GET` | `/tasks/{taskId}` | Single task or 404 |

Factories registered but not fully exposed: `UserFactory`, `TaskStepFactory`.  
`RabbitMqManager` is registered and queues are ensured at startup; **no job-enqueue endpoint exists yet**.

HTTP scratch file: `bb.api/bb.api.http` (host default `http://localhost:5037`).

## Persistence

Database name: `bbdb` (compose seed / `MongoService.DatabaseName`).  
`MongoService` currently hardcodes `mongodb://localhost:27017` — compose sets `ConnectionString` env vars that the code does not read yet.

| Collection | Table class | Implemented | Missing |
|-|-|-|-|
| `usertable` | `UserTable` | `GetAll`, `GetByEmail` | `Create`, `Update`, `Delete`, `GetById` |
| `tasktable` | `TaskTable` | `GetAll`, `GetById` | `Create`, `Update`, `Delete` |
| `tasksteptable` | `TaskStepTable` | `GetAll`, `GetById` | `Create`, `Update`, `Delete` |

Seed data (`bb.db.server/init-mongo.js`): 3 sample users (no `id` field), 1 task (`5FCEEFF4-A1C1-4B8C-810F-2AFFC95BFC22`), 1 task step (`2D87D33F-A7E6-4FB0-ABA0-61396C723284`).

Known interface debt:

- `IMongoDbBase<T>.GetAll()` returns `T`, while tables expose `IReadOnlyList<T>` and explicitly throw on the interface mapping.
- `IMongoDbFactory` lives in leftover namespace `davek.dev.todo` and is unused.

## Web UI

`bb.web` is a Fluent UI Blazor Server template. Nav: Home, Counter, Weather. Theme switcher exists. No pages for Tasks, Jobs, Users, Results, or Reports. Compose sets `ApiUrl=http://bb-api:8080`, but `bb.web/appsettings.json` has no `ApiUrl` and `Program.cs` does not register an API client.

## Conventions for agents

- Use **.NET 10**, nullable enabled, implicit usings.
- Keep domain types in `bb.domain`; persistence in `bb.db`; transport in `bb.queue`; HTTP mapping in `bb.api` factories + `Program.cs` endpoints.
- Prefer constructor DI already used by factories/tables.
- Add or extend tests in `bb.test` for every new feature (MSTest + Moq patterns already present).
- Internals are visible to `bb.test` from `bb.db` and `bb.queue`.
- Do not invent packages/licenses/reports schemas until domain records for them are added here.
- When changing queue payloads, update codec tests and keep compress-then-encrypt order.
- Local infra: `docker compose -f docker-compose.dev.yml up -d` then run API/agent/web from the host debugger.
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

## Suggested first vertical slice

Ship end-to-end job flow before product extras:

1. Domain: `Job.Status` + `JobResult` / `JobError`.
2. DB: job (+ result) tables with Create/Get; fix `MongoService` config.
3. API: `POST /jobs`, `GET /jobs`, `GET /jobs/{id}`; configurable RabbitMQ.
4. Queue: result/error publish helpers; real encryption or an explicit “dev plaintext” flag.
5. Agent: execute commands (even locally first), publish result/error, then integrate `bb.kali`.
6. Tests for each layer; only then Blazor pages.

## Todo — elements to create

Prioritized backlog derived from the overview docs vs what the source actually implements. Check items off in PRs and update this list.

### P0 — Make the job pipeline real

- [ ] Add `Job.Status` (and related enums: queued / running / succeeded / failed / cancelled) to `bb.domain` and document it here.
- [ ] Add domain types for `JobResult` / `JobError` (or equivalent) used on the `result` and `error` queues.
- [ ] Implement real encryption in `JobMessageCodec.Encrypt` / `Decrypt` (keep compress → encrypt order; set `x-encrypted` correctly).
- [ ] API: `POST /jobs` (create Job from Task + parameters, persist if needed, `JobManagement.AddJob`).
- [ ] API: `GET /jobs`, `GET /jobs/{id}` with status/results.
- [ ] Agent: expand `JobProcessor` to resolve each `JobStep`, apply env vars, and execute `TaskStep.Command`.
- [ ] Agent: publish outcomes to `result` / `error` queues; ack only after successful handoff.
- [ ] Wire agent execution against `bb.kali` (SSH, container exec, or sidecar). Add `bb.kali` to compose with healthchecks.
- [ ] Persist job run state + results in Mongo (`jobtable` / `jobresulttable` or agreed names) with table classes + tests.

### P1 — Complete CRUD and API surface

- [ ] Implement `Create` / `Update` / `Delete` on `TaskTable`, `TaskStepTable`, `UserTable`.
- [ ] Implement `UserTable.GetById`.
- [ ] Fix `IMongoDbBase<T>` so `GetAll` returns `IReadOnlyList<T>` (or drop the broken explicit implementations).
- [ ] Remove or replace unused `IMongoDbFactory` (`davek.dev.todo` namespace).
- [ ] Make `MongoService` read `ConnectionString` / database name from configuration or env (compose already passes `ConnectionString`).
- [ ] Make `bb.api` RabbitMQ host/credentials configurable (today hardcoded `localhost`/`guest`/`guest`).
- [ ] Expose TaskStep and User endpoints (`GET/POST/PUT/DELETE`) via existing factories.
- [ ] Seed Guids for users in `init-mongo.js` to match `User.Id`.
- [ ] Put `EnvironmentVariable` and `Queue` into `namespace bb.domain`.

### P2 — Admin website

- [ ] Replace template Counter/Weather pages with Black Boxes navigation.
- [ ] HTTP client to `bb.api` using `ApiUrl` (add to appsettings + compose).
- [ ] Pages: Task list/detail/editor (including TaskSteps + env vars).
- [ ] Pages: create Job from Task, monitor Job status, view results.
- [ ] Pages: Users (list/activate).
- [ ] Pages: Reports (once report model exists).

### P3 — Product features named in the original overview

- [ ] Packages model + API + UI (what can be installed/run on agents).
- [ ] Licenses model + API + UI.
- [ ] Reports generation/storage/download.
- [ ] Crash report intake from agents (`error` queue → API/DB → UI).
- [ ] Scheduling / daily automated runs (overview goal).
- [ ] Target inventory (identified / self-identified hosts).

### P4 — Hardening and cleanup

- [ ] Decide fate of empty `bb.engine/` (delete or rebuild).
- [ ] Align `.continue/rules/readme.md` with real paths (`bb.db`, not `bb.api.db`).
- [ ] AuthN/AuthZ for `bb.api` and `bb.web`.
- [ ] Replace Kali image default credentials / lock down SSH for non-dev use.
- [ ] Agent tests for `JobProcessor` once execution exists.
- [ ] Integration tests for API + Mongo + RabbitMQ.
- [ ] Observability: structured logging, correlation id from Job through agent results.

## Working agreement

1. Read this file before scaffolding new projects or endpoints.
2. After implementing a backlog item, mark it done here in the same change.
3. When you add a domain field, collection, queue, or route, document it in the matching section above.
4. Prefer small vertical slices (domain → db → api → test → optional UI) over large unfinished layers.
