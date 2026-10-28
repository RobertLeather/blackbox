# Black Boxes — Agentic Development Guide

This document is the working map for humans and coding agents: projects, files, routes, collections, queues, and the live backlog. Prefer this file over assumptions when changing **how** the system is built. Expand it when you add a project, endpoint, collection, queue, or domain type.

Product contract (what must be true, invariants, requirement IDs): [`requirements.md`](../requirements.md) at the repo root. Prefer that file for **what** to implement; prefer this file for **where** it lives today. Update both when a requirement's status changes.

## Project Overview

Black Boxes is an automated, distributed cybersecurity testing platform. An admin site and API define reusable security **Tasks** and **TaskSteps** (blueprints). Creating a **Job** copies those steps into **JobSteps** — title, description, `Command`, and environment defaults — then lets the user set environment values for that run. The job-create UI never shows or edits `Command`. Worker **agents** run each queued job's `JobStep.Command` over SSH to Kali. Results and failures flow back through RabbitMQ into MongoDB for reporting.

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

## User Roles and Permissions

**Status: planned (P5).** The API and web app are open today. `User` has no `Role` field. This section is the contract for the RBAC slice; do not add extra roles.

Each user has exactly one of three roles. After AuthN (`REQ-SEC-001`), authorization uses that role (`REQ-USR-004`–`REQ-USR-008`, `REQ-SEC-005`). Roles do not waive `INV-*` — Superuser included.

| Role | Enum | Intent |
|-|-|-|
| Superuser | `UserRole.Superuser` | Full product access: configuration, user and role management, licenses, packages, catalog settings. |
| Administrator | `UserRole.Administrator` | Operate the screening platform: Task/TaskStep blueprints, schedules, all jobs, reports, crash reports. No core platform settings. |
| User | `UserRole.User` | Create jobs from existing blueprints and view **own** runs, results, and reports. No blueprint edits and no global settings. |

Default on create, and for legacy Mongo rows with a missing role: `User` (normalize on read/write, same pattern as `Task.Version`).

### Permission matrix (planned)

| Capability | User | Administrator | Superuser |
|-|-|-|-|
| Home | yes | yes | yes |
| Tasks / TaskSteps read | yes | yes | yes |
| Tasks / TaskSteps write (including `Command`) | no | yes | yes |
| Jobs create | yes | yes | yes |
| Jobs / results read | **own** (`Job.UserId`) | all | all |
| Reports generate / read / download | own jobs | all | all |
| Schedules CRUD | no | yes | yes |
| Crash reports list / get / delete | no | yes | yes |
| Packages CRUD | no | no | yes |
| Licenses CRUD | no | no | yes |
| Users CRUD and role assignment | no | no | yes |
| Settings Update (catalog) | no | no | yes |
| Waive `INV-*` | no | no | no |

Process identities (not user roles): `bb.agent` crash ingest (`POST /crash-reports`) and `ScheduleMonitorService`. Those paths stay available to the process.

Last-active-Superuser protection: refuse delete or demote when it would leave zero active Superusers.

Nav gating (planned): User sees Home, Tasks (read), Jobs, Reports. Administrator adds Schedule and Crash reports. Superuser adds Packages and Settings.

### Implementation slice (P5)

Vertical slice: `bb.domain` (`UserRole` + `User.Role`) → `bb.db` / `init-mongo.js` seed → `bb.api` user CRUD → `bb.test` → Settings Users UI → after AuthN, endpoint policies + nav gating. Document the new enum/field here when it lands. Seed: Alice `Superuser`, Bob `Administrator`, Charlie `User`.

## Terms / Projects

| Project | Path | Role | Status |
|-|-|-|-|
| `bb.web` | `bb.web/` | Admin Blazor Server app (Fluent UI). Creates jobs, reads results, produces reports. | Tasks / Jobs / Schedule / Packages / Reports / Crash reports / Settings (Update + Users + Licenses) + `BlackBoxApiClient` via `ApiUrl`. User roles/nav gating planned (P5). |
| `bb.api` | `bb.api/` | HTTP API for tasks, users, jobs, packages, licenses, reports, crash reports, schedules. | Full CRUD for tasks/task-steps/users/packages/licenses/schedules; jobs `GET`/`POST`; report generate/download; crash ingest; `ScheduleMonitorService` enqueues due jobs. |
| `bb.db` | `bb.db/` | MongoDB access layer (`MongoService` + table classes). | Full CRUD for Task/TaskStep/User/Job/JobResult/Package/License/Report/CrashReport/ScheduleTrigger; JobError create/get. |
| `bb.domain` | `bb.domain/` | Shared domain records (Tasks, Jobs, Users, Packages, Licenses, Reports, CrashReports, ScheduleTriggers, Queue metadata). Docs historically called this `bb.db.domain`; the real project name is `bb.domain`. | Includes `JobStatus`, `JobResult`, `JobError`, `JobStepResult`, `OnFailureEnum`, `ReportFormat`, `ScheduleRecurrence`, `ScheduleDays`. `UserRole` planned (P5). |
| `bb.agent` | `bb.agent/` | Worker that pulls Jobs from the `job` queue and executes steps. Single-threaded by design: scale out with more agent instances later (Kubernetes on demand). Proof-of-concept beta today. | Runs each `JobStep.Command` over SSH to Kali (no TaskStep lookup), persists + publishes results/errors, writes `CrashReport` on failure. |
| `bb.kali` | `bb.kali/` | Kali Linux image with Metasploit and SSH. | Wired into `docker-compose.yml` and `docker-compose.dev.yml` (SSH on port 22 / host `2222`). |
| `bb.queue` | `bb.queue/` | RabbitMQ manager, job encode/decode, publish/consume helpers. | Job/result/error publish helpers; AES-GCM encryption after zstd. |
| `bb.queue.server` | `bb.queue.server/` | RabbitMQ 3.13 management Dockerfile. | Working. |
| `bb.db.server` | `bb.db.server/` | MongoDB 7 Dockerfile + `init-mongo.js` seed data. | Seeds users/tasks/steps + empty job/schedule collections. |
| `bb.test` | `bb.test/` | MSTest unit + integration-style tests for queue, DB tables, agent, API schedule monitor. | Codec, JobManagement, RabbitMqManager, tables, JobProcessor, ScheduleCalculator/Factory/Monitor. |

Infrastructure compose files (run with **Docker Desktop** in the development environment — `docker compose`, filenames keep the `docker-compose*.yml` convention):

| File | Use |
|-|-|
| `docker-compose.yml` | Full stack: Mongo, RabbitMQ, Kali, API, web, agent. |
| `docker-compose.dev.yml` | Host-debug deps: Mongo (`27017`), RabbitMQ (`5672` / `15672`), Kali SSH (`2222`). |

## Key source files

| Area | Files |
|-|-|
| Domain | `bb.domain/tasks/Task.cs`, `TaskStep.cs`, `EnvironmentalVariable.cs`; `bb.domain/queue-jobs/Job.cs`, `JobStatus.cs`, `JobStep.cs`, `JobResult.cs`, `JobError.cs`, `JobStepResult.cs`; `bb.domain/User.cs`; `bb.domain/UserRole.cs` (planned, P5); `bb.domain/ScheduleTrigger.cs`, `ScheduleRecurrence.cs`, `ScheduleDays.cs`; `bb.domain/queue/Queue.cs`, `OnFailureEnum.cs`; `bb.domain/EnumExtensions.cs` |
| Persistence | `bb.db/MongoService.cs`; `TaskTable.cs`, `TaskStepTable.cs`, `UserTable.cs`, `JobTable.cs`, `JobResultTable.cs`, `JobErrorTable.cs`, `ScheduleTriggerTable.cs` |
| Queue | `bb.queue/RabbitMqManager.cs`, `JobManagement.cs`, `ResultManagement.cs`, `ErrorManagement.cs`, `JobMessageCodec.cs`, `JobDelivery.cs`, `setup.cs` |
| API | `bb.api/Program.cs`; `JobFactory.cs`, `CreateJobRequest.cs` (`JobStepTemplate`), `TaskFactory.cs`, `TaskStepFactory.cs`, `UserFactory.cs`, `ScheduleTriggerFactory.cs`, `ScheduleCalculator.cs`, `ScheduleMonitorService.cs` |
| Web | `bb.web/Program.cs`; `Services/BlackBoxApiClient.cs`, `Services/ApiModels.cs`; pages under `Components/Pages/{Tasks,Jobs,Schedules,Packages,Reports,CrashReports,Settings}` (`Users`/`Licenses` redirect into Settings) |
| Agent | `bb.agent/Program.cs`, `JobProcessor.cs`, `SshCommandExecutor.cs`, `ICommandExecutor.cs` |
| Seed / infra | `bb.db.server/init-mongo.js`; `docker-compose.yml`; `docker-compose.dev.yml` |
| Tests | `bb.test/JobManagementTests.cs`, `JobMessageCodecTests.cs`, `JobProcessorTests.cs`, `JobFactoryTests.cs`, `JobTableTests.cs`, `RabbitMqManagerTests.cs`, `TaskTableTests.cs`, `TaskStepTableTests.cs`, `TaskStepFactoryTests.cs`, `EnumExtensionsTests.cs`, `UserTableTests.cs`, `ScheduleTriggerTableTests.cs`, `ScheduleCalculatorTests.cs`, `ScheduleTriggerFactoryTests.cs`, `ScheduleMonitorTests.cs` |

## Domain Model (from source)

Namespace: `bb.domain`.

### Task / TaskStep → Job / JobStep (blueprint vs run)

**Task** and **TaskStep** are reusable blueprints. Example: Task "Test a WordPress site" with one TaskStep per security test (plugin enumeration, weak credential checks, and so on).

**Today:** blueprints are stored locally in Mongo (`tasktable` / `tasksteptable`) and edited in the admin Task UI.

**Future plan:** Tasks and TaskSteps will be **downloaded and updated from the internet** (a remote catalog / feed). Local Mongo remains the working copy the API and job-create flow use. A sync step will pull new and updated blueprints into those collections. Already-created Jobs keep their JobStep snapshots (including `Command`); catalog updates change future jobs only. See backlog **P6**.

**Job** and **JobStep** are a concrete run. Creating a job copies each TaskStep into a JobStep, then the user sets environment values for that run.

| Concern | Rule |
|-|-|
| What is copied onto `JobStep` | `StepNumber`, `TaskStepId`, `Title`, `Description`, **`Command`**, `OnFailureAction`, `RequeueCount`, and environment variable defaults |
| What the user edits on `/jobs/new` | Environment variable **values** only (plus task/user/job name). Title, description, and on-failure policy are shown read-only. |
| What `/jobs/new` must never show or accept | `Command` |
| How job create loads steps | `GET /tasks/{taskId}/job-step-templates` — title, description, on-failure policy, env defaults only (no `Command` in that response) |
| Where `Command` is authored today | Task editor (`/tasks/{id}`) on `TaskStep.Command` (local blueprint) |
| Where blueprints will come from later | Remote internet catalog; sync downloads/updates Task + TaskStep records locally (P6) |
| What the agent executes | `JobStep.Command` from the queued Job (snapshot). It does not re-read `TaskStep` at runtime. |
| `POST /jobs` body | May send env overrides per `TaskStepId`. Must not send `Command`; `JobFactory` always copies `Command` from the TaskStep. |



### Task (blueprint)

Source: `bb.domain/tasks/Task.cs`

Local reusable screening workflow. Today created/edited in admin UI; later also downloaded/updated from a remote internet catalog (P6).

| Field | Type | Notes |
|-|-|-|
| `TaskId` | `Guid` | Required. Unique task definition id. One working copy per id in Mongo. |
| `Title` | `string` | Required. Example: "Test a WordPress site". |
| `Description` | `string` | Defaults to empty. |
| `Version` | `string` | Semver catalog version (default `1.0.0`). Used for download integrity: compare local vs remote before updating the working copy. Normalized to `1.0.0` on create/update/read when blank or missing in Mongo. |
| `Steps` | `List<TaskStep>` | Ordered security-test templates for jobs created from this task. |

Mongo collection: `tasktable` (via `TaskTable`). Indexes: unique `taskId`, non-unique `version`. Queries: `GetAll`, `GetById`, `GetByIdAndVersion`, `GetByVersion` (version lookups normalize blank/missing to `1.0.0` then compare in process so legacy rows still match). Local working copy; catalog sync (P6) updates `Version` in place when a newer blueprint is applied.

### TaskStep (individual security-test template)

Source: `bb.domain/tasks/TaskStep.cs`

| Field | Type | Notes |
|-|-|-|
| `TaskStepId` | `Guid` | Required. |
| `TaskId` | `Guid` | Parent task. |
| `StepNumber` | `int` | Order within the task. |
| `Title` | `string` | Required. User-facing name of the security test. |
| `Description` | `string` | Defaults to empty. |
| `Command` | `string` | Shell / tool command on the blueprint. Copied onto `JobStep.Command` when a job is created. Today edited locally; later supplied/updated via remote catalog sync (P6). |
| `OnFailureAction` | `OnFailureEnum` | What to do when the step fails. Default `Stop`. Shown as a radio list using `EnumExtensions.GetDescription`. Copied onto `JobStep`. |
| `RequeueCount` | `short` | Max requeues when `OnFailureAction` is `LimitedRequeue`. Default `0`. Must be &gt; 0 for `LimitedRequeue`. Copied onto `JobStep`. |
| `EnvironmentVariables` | `List<EnvironmentVariable>` | Defaults / placeholders; user sets values when creating a job. |

Mongo collection: `tasksteptable` (via `TaskStepTable`). Local working copy today; future sync from an internet catalog (P6) will create/update rows here.

### OnFailureEnum

Source: `bb.domain/queue/OnFailureEnum.cs`. Human-readable labels come from `[Description]` via `EnumExtensions.GetDescription`.

| Value | Description |
|-|-|
| `Stop` | Stop execution of the job |
| `SkipStep` | Skip the current step |
| `LimitedRequeue` | Requeue the step with a limit |
| `UnlimitedRequeueUntilManualStop` | Requeue the step until manually stopped |

### EnvironmentVariable

Source: `bb.domain/tasks/EnvironmentalVariable.cs` (filename spelling differs from type name).

| Field | Type |
|-|-|
| `Name` | `string` |
| `Value` | `string` |

### Job (queued work unit)

Source: `bb.domain/queue-jobs/Job.cs`

A concrete run of a Task. Serialized as JSON, optionally zstd-compressed, then AES-GCM encrypted. Transit headers: `x-zstd-level`, `x-encrypted`.

| Field | Type | Notes |
|-|-|-|
| `Id` | `Guid` | Job instance id. |
| `Name` | `string` | Display / log name. |
| `CreatedAt` | `DateTime` | Creation timestamp. |
| `TaskId` | `Guid` | Source task blueprint. |
| `UserId` | `Guid` | Who kicked it off. |
| `Status` | `JobStatus` | `Queued` / `Running` / `Succeeded` / `Failed` / `Cancelled`. Defaults to `Queued`. |
| `Steps` | `List<JobStep>` | Full copies of TaskSteps for this run (includes `Command` + runtime env values). |

Mongo collection: `jobtable` (via `JobTable`).

### JobStep (copied TaskStep with runtime parameters)

Source: `bb.domain/queue-jobs/JobStep.cs`

Snapshot of a TaskStep at job-create time. Includes `Command`. The agent runs this copy; later edits to the TaskStep blueprint do not change already-queued or stored JobSteps.

| Field | Type | Notes |
|-|-|-|
| `Id` | `Guid` | JobStep instance id. |
| `JobId` | `Guid` | Parent job. |
| `StepNumber` | `int` | Copied from TaskStep. |
| `TaskStepId` | `Guid` | Source TaskStep id (traceability). |
| `Title` | `string` | Copied from TaskStep; shown on job UI. |
| `Description` | `string` | Copied from TaskStep; shown on job UI. |
| `Command` | `string` | Copied from TaskStep; stored on the Job and executed by the agent; never shown or edited on `/jobs/new`. |
| `OnFailureAction` | `OnFailureEnum` | Copied from TaskStep; shown read-only on job-create and job-detail as a radio list of descriptions. |
| `RequeueCount` | `short` | Copied from TaskStep; shown with the on-failure radios when the action is `LimitedRequeue`. |
| `EnvironmentVariables` | `List<EnvironmentVariable>` | Runtime values for this run (user may override defaults). |

### JobResult / JobStepResult / JobError

Sources: `bb.domain/queue-jobs/JobResult.cs`, `JobStepResult.cs`, `JobError.cs`

| Type | Key fields | Collection / queue |
|-|-|-|
| `JobResult` | `Id`, `JobId`, `CompletedAt`, `Status`, `Steps` | `jobresulttable` + `result` queue |
| `JobStepResult` | `JobStepId`, `StepNumber`, `ExitCode`, `Stdout`, `Stderr`, `StartedAt`, `CompletedAt` | Embedded in `JobResult` |
| `JobError` | `Id`, `JobId`, `FailedAt`, `Message`, `StackTrace?`, `StepNumber?` | `joberrortable` + `error` queue |

### User

Source: `bb.domain/User.cs`

| Field | Type | Notes |
|-|-|-|
| `Id` | `Guid` | |
| `FirstName` | `string` | |
| `LastName` | `string` | |
| `Email` | `string` | Unique. |
| `IsActive` | `bool` | Inactive users cannot authenticate once AuthN lands. |
| `CreatedAt` | `DateTime` | |
| `Role` | `UserRole` | **Planned (P5).** `Superuser` / `Administrator` / `User`. Default `User`. Missing Mongo values normalize to `User`. |

Mongo collection: `usertable` (via `UserTable`). Seed index: unique on `email`. Role is not stored yet.

### UserRole (planned)

Source (planned): `bb.domain/UserRole.cs`. Human-readable labels via `[Description]` and `EnumExtensions.GetDescription`. Contract and permission matrix: § User Roles and Permissions.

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

### ScheduleTrigger

Sources: `bb.domain/ScheduleTrigger.cs`, `ScheduleRecurrence.cs`, `ScheduleDays.cs`

User-defined schedule that creates and enqueues a job when its next run time is reached. The API hosts `ScheduleMonitorService` (poll every 15s) which reads due rows from Mongo and calls `JobFactory.Create`.

| Field | Type | Notes |
|-|-|-|
| `Id` | `Guid` | |
| `Name` | `string` | Required display name. |
| `TaskId` | `Guid` | Task blueprint used when the schedule fires. |
| `UserId` | `Guid` | User attributed on created jobs. |
| `JobName` | `string` | Optional job name; empty uses the task title. |
| `Recurrence` | `ScheduleRecurrence` | `Once` / `Daily` / `Weekly`. |
| `ScheduledAt` | `DateTime` | Once: UTC fire time. Daily/Weekly: reference UTC whose time-of-day is reused. |
| `DaysOfWeek` | `ScheduleDays` | Flags bitmask for Weekly (`Sunday=1` … `Saturday=64`). |
| `IsEnabled` | `bool` | Disabled schedules are ignored by the monitor. |
| `NextRunAt` | `DateTime?` | Next UTC fire time; null when disabled or exhausted. |
| `LastRunAt` | `DateTime?` | |
| `LastJobId` | `Guid?` | Most recent job created by this trigger. |
| `CreatedAt` | `DateTime` | |

Mongo collection: `scheduletriggertable` (via `ScheduleTriggerTable`). `GetDue(utcNow)` returns enabled rows with `NextRunAt <= utcNow`.

After a successful fire: Once schedules clear `NextRunAt` and set `IsEnabled=false`; Daily/Weekly advance `NextRunAt` via `ScheduleCalculator`.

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
5. `JobProcessor` marks the job `Running`, applies each JobStep's env vars, executes `JobStep.Command` on Kali via SSH.
6. On success: persist `JobResult`, publish `result` queue, set status `Succeeded`, ack.
7. On failure: persist `JobError`, publish `error` queue, set status `Failed`, ack (no requeue for this PoC).

## HTTP API (implemented)

Base app: Minimal APIs in `bb.api/Program.cs`. Dev OpenAPI + Swagger UI enabled (`launchUrl: swagger`).

| Method | Route | Behavior |
|-|-|-|
| `GET` | `/version` | Returns `1.0.0` |
| `GET` | `/tasks` | All tasks via `TaskFactory` → `TaskTable.GetAll()` (includes `Version`) |
| `GET` | `/tasks/{taskId}` | Single task or 404 |
| `GET` | `/tasks/{taskId}/versions/{version}` | Task by id **and** exact catalog `Version`, or 404 (integrity lookup) |
| `GET` | `/tasks/by-version/{version}` | All local tasks with that `Version` |
| `GET` | `/tasks/{taskId}/job-step-templates` | Job-create projection only: title, description, env defaults. Omits `Command`. 404 if task missing. (Create still copies `Command` onto each JobStep server-side.) |
| `POST` | `/tasks` | Create task (assigns `TaskId` when empty; defaults `Version` to `1.0.0` when blank) |
| `PUT` | `/tasks/{taskId}` | Replace task or 404 (normalizes blank `Version`) |
| `DELETE` | `/tasks/{taskId}` | Delete task or 404 |
| `GET` | `/task-steps` | All task steps via `TaskStepFactory` |
| `GET` | `/task-steps/{taskStepId}` | Single task step or 404 |
| `POST` | `/task-steps` | Create step (parent task must exist; assigns `TaskStepId` when empty) |
| `PUT` | `/task-steps/{taskStepId}` | Replace step or 404 |
| `DELETE` | `/task-steps/{taskStepId}` | Delete step or 404 |
| `GET` | `/users` | All users via `UserFactory`. Superuser-only once RBAC lands (P5). |
| `GET` | `/users/{userId}` | Single user or 404. Superuser-only once RBAC lands (P5). |
| `POST` | `/users` | Create user (unique email; assigns `Id`/`CreatedAt` when empty; default `Role=User` once P5 lands). Superuser-only once RBAC lands. |
| `PUT` | `/users/{userId}` | Replace user or 404. Superuser-only once RBAC lands; last-active-Superuser protection. |
| `DELETE` | `/users/{userId}` | Delete user or 404. Superuser-only once RBAC lands; last-active-Superuser protection. |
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
| `GET` | `/schedules` | All schedule triggers |
| `GET` | `/schedules/{scheduleId}` | Single schedule or 404 |
| `POST` | `/schedules` | Create schedule (validates task/user; computes `NextRunAt`) |
| `PUT` | `/schedules/{scheduleId}` | Replace schedule or 404 |
| `DELETE` | `/schedules/{scheduleId}` | Delete schedule or 404 |

`ScheduleMonitorService` is registered as a hosted background service in `bb.api`. It polls `ScheduleTriggerTable.GetDue` every 15 seconds and enqueues jobs through `JobFactory` when `NextRunAt` is reached.

RabbitMQ host/credentials come from `RABBITMQ_HOST` / `RABBITMQ_USERNAME` / `RABBITMQ_PASSWORD`.

HTTP scratch file: `bb.api/bb.api.http` (host default `http://localhost:5037`).

## Persistence

Database name: `bbdb` (`MongoService.ResolveDatabaseName()`, override with `MONGODB_DATABASE`).  
Connection string: `ConnectionString` or `MONGODB_CONNECTION_STRING`, default `mongodb://localhost:27017`.

`MongoService` maps domain `Id` properties to BSON element `id` (string Guids) and clears the default `_id` member for `User`, `Package`, `License`, `Report`, `CrashReport`, `ScheduleTrigger`, `Job`, `JobResult`, `JobError`, and `JobStep`, so unique indexes on `id` from `init-mongo.js` receive the Guid.

| Collection | Table class | Implemented | Missing |
|-|-|-|-|
| `usertable` | `UserTable` | `Create`, `GetAll`, `GetById`, `GetByEmail`, `Update`, `Delete` | — |
| `tasktable` | `TaskTable` | `Create`, `GetAll`, `GetById`, `GetByIdAndVersion`, `GetByVersion`, `Update`, `Delete` | unique `taskId`; index `version` |
| `tasksteptable` | `TaskStepTable` | `Create`, `GetAll`, `GetById`, `Update`, `Delete` | — |
| `jobtable` | `JobTable` | `Create`, `GetAll`, `GetById`, `Update`, `UpdateStatus`, `Delete` | — |
| `jobresulttable` | `JobResultTable` | `Create`, `GetAll`, `GetById`, `GetByJobId`, `Update`, `Delete` | — |
| `joberrortable` | `JobErrorTable` | `Create`, `GetAll`, `GetById`, `GetByJobId` | — |
| `packagetable` | `PackageTable` | `Create`, `GetAll`, `GetById`, `Update`, `Delete` | — |
| `licensetable` | `LicenseTable` | `Create`, `GetAll`, `GetById`, `GetByKey`, `Update`, `Delete` | — |
| `reporttable` | `ReportTable` | `Create`, `GetAll`, `GetById`, `GetByJobId`, `Update`, `Delete` | — |
| `crashreporttable` | `CrashReportTable` | `Create`, `GetAll`, `GetById`, `GetByJobId`, `Update`, `Delete` | — |
| `scheduletriggertable` | `ScheduleTriggerTable` | `Create`, `GetAll`, `GetById`, `GetDue`, `Update`, `Delete` | — |

Seed data (`bb.db.server/init-mongo.js`): 3 sample users with lowercase `id` values (Alice, Bob, Charlie; no `role` yet — P5 will set Alice `Superuser`, Bob `Administrator`, Charlie `User`), 1 smoke task (`5fceeff4-a1c1-4b8c-810f-2affc95bfc22`), 1 task step with command `echo "blackbox-poc:$GREETING"`, 1 package + 1 license, empty job/result/error/report/crash/schedule collections.

`IMongoDbBase<T>.GetAll()` returns `IReadOnlyList<T>` and matches the table implementations.

## Web UI

`bb.web` is a Fluent UI Blazor Server admin app. Theme switcher remains. Nav: Home, Tasks, Jobs, Schedule, Packages, Reports, Crash reports, Settings.

| Route | Page | Behavior |
|-|-|-|
| `/` | Home | Job and report counts + quick links (Create job, Open reports) |
| `/tasks` | Task list | List tasks with `Version`; open editor |
| `/tasks/new`, `/tasks/{taskId}` | Task editor | Create/update/delete task (including `Version`); manage TaskSteps including `Command`, on-failure radios, requeue count, and env vars |
| `/jobs` | Job list | List jobs by created time |
| `/jobs/new` | Create job | Pick task + active user; load step templates without `Command`; user sets env values only; on-failure policy is shown read-only; `POST /jobs` copies full TaskSteps (including `Command`, `OnFailureAction`, `RequeueCount`) into JobSteps |
| `/jobs/{jobId}` | Job detail | Status, steps (title/description/on-failure/env; not `Command`), result stdout/stderr, error; auto-refresh while queued/running |
| `/schedules` | Schedule | Month calendar with scheduled days highlighted; right-hand timeline of that day's jobs in time order; create Once/Daily/Weekly triggers |
| `/packages` | Packages | List/create/activate/delete packages |
| `/settings` | Settings | **Update** panel (prototype catalog check/download using Task `Version`) + **Users** (create/list/activate; role assignment planned in P5) + **Licenses** (create/list/activate/delete). Superuser-only once RBAC lands. |
| `/licenses` | (redirect) | Navigates to `/settings#licenses` |
| `/users` | (redirect) | Navigates to `/settings#users` |
| `/reports` | Reports | Generate from job; list/download/delete |
| `/reports/{reportId}` | Report detail | Summary + full content |
| `/crash-reports` | Crash reports | List agent/API crashes; manual ingest |

HTTP access goes through `bb.web.Services.BlackBoxApiClient` (`AddHttpClient`). Base URL from config/env `ApiUrl` (appsettings default `http://localhost:5037`; compose `http://bb-api:8080`). Project references `bb.domain` for shared records.

## Conventions for agents

- Use **.NET 10**, nullable enabled, implicit usings.
- Keep domain types in `bb.domain`; persistence in `bb.db`; transport in `bb.queue`; HTTP mapping in `bb.api` factories + `Program.cs` endpoints.
- Prefer constructor DI already used by factories/tables.
- Add or extend tests in `bb.test` for every new feature (MSTest + Moq patterns already present).
- Internals are visible to `bb.test` from `bb.db`, `bb.queue`, and `bb.agent`.
- Extend packages/licenses/reports/crash-report/schedule/user-role schemas in `bb.domain` first, then tables/API/UI.
- When changing queue payloads, update codec tests and keep compress-then-encrypt order.
- Local infra uses **Docker Desktop**: `docker compose -f docker-compose.dev.yml up -d` then run API/agent/web from the host debugger. For host agent → Kali use `KALI_HOST=localhost` and `KALI_PORT=2222`.
- After finishing a backlog item, check it off in this file in the same change and document any new field, route, collection, or queue.

## Local run (quick)

The development environment runs containers with **Docker Desktop**. Start Docker Desktop before running Compose. Compose file names remain `docker-compose*.yml`; invoke them with `docker compose`.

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

P0–P3 product models are in place (packages/licenses/reports/crash reports/scheduling/job-create blueprint UX). Remaining P3 item is target inventory. Next useful slices: local developer tooling (P4), hardening/auth plus user roles and permissions (P5), then remote Task/TaskStep catalog download and update from the internet (P6).

## Todo — elements to create

Prioritized backlog derived from the overview docs vs what the source actually implements. Check items off in PRs and update this list.

### P0 — Make the job pipeline real

- [x] Add `Job.Status` (and related enums: queued / running / succeeded / failed / cancelled) to `bb.domain` and document it here.
- [x] Add domain types for `JobResult` / `JobError` (or equivalent) used on the `result` and `error` queues.
- [x] Implement real encryption in `JobMessageCodec.Encrypt` / `Decrypt` (keep compress → encrypt order; set `x-encrypted` correctly).
- [x] API: `POST /jobs` (create Job from Task + parameters, persist if needed, `JobManagement.AddJob`).
- [x] API: `GET /jobs`, `GET /jobs/{id}` with status/results.
- [x] Agent: expand `JobProcessor` to apply each JobStep's env vars and execute `JobStep.Command` (copied from TaskStep at create).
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
- [x] Pages: Users (list/activate). — moved onto Settings (`/settings#users`); `/users` redirects.
- [x] Pages: Reports (once report model exists).

### P3 — Product features named in the original overview

- [x] Packages model + API + UI (what can be installed/run on agents).
- [x] Licenses model + API + UI.
- [x] Reports generation/storage/download.
- [x] Crash report intake from agents (`error` queue → API/DB → UI). — agent writes `CrashReport` on job failure; API ingest + UI list.
- [x] Scheduling / daily automated runs (overview goal). — `ScheduleTrigger` + CRUD + API monitor enqueues due jobs; Schedule page calendar + timed list.
- [x] Job create UX: Task/TaskStep blueprints copy into JobSteps including `Command`. Create UI (`job-step-templates` + `/jobs/new`) never shows/edits `Command`; user sets env values only. Agent executes stored `JobStep.Command`.
- [ ] Target inventory (identified / self-identified hosts).

### P4 — Local developer tooling

Developer workflows are local-first and must not depend on remote MCP servers, hosted browser automation, or service credentials. Use the local Git CLI and VS Code workspace tools for repository and file operations. Run the application and its dependencies locally; local containers use **Docker Desktop**.

- [ ] Add local Playwright browser automation for `bb.web` (Schedule calendar, CRUD pages, regressions); install/run the test runner and browser locally.
- [x] Use local Git and workspace tools for status, diffs, history, and repository files; GitHub MCP is not required.
- [ ] Inspect MongoDB through the local MongoDB container with a read-only shell/session against `mongodb://localhost:27017/bbdb`.
- [x] Use checked-in documentation and local workspace search for framework/library references; no hosted docs-fetch or filesystem MCP is required.
- [x] Keep local developer setup documented here; no remote MCP configuration or tokens are required.
- [ ] Verify Schedule and other admin pages end-to-end in a locally run browser after each UI change. Until local browser automation is added, verify manually against the locally running app.

### P5 — Hardening and cleanup

- [x] Decide fate of empty `bb.engine/` (delete or rebuild). — deleted; no longer referenced.
- [ ] AuthN for `bb.api` and `bb.web` (identity / session). API and UI remain open until this lands (`REQ-SEC-001`, `REQ-API-006`).
- [ ] User roles and permissions (RBAC). **Planned — not in source.** Contract: § User Roles and Permissions; `REQ-USR-004`–`REQ-USR-008`, `REQ-SEC-005`.
  - [ ] Domain: `UserRole` enum (`Superuser` / `Administrator` / `User`) + `User.Role`; default `User`; missing/blank Mongo values normalize to `User`.
  - [ ] Seed: Alice `Superuser`, Bob `Administrator`, Charlie `User`. Settings Users create/list/edit `Role`.
  - [ ] Only Superuser may assign roles; refuse delete or demote of the last active Superuser.
  - [ ] After AuthN: API 401/403 per the permission matrix; `bb.web` hides disallowed nav and actions. Agent ingest and the schedule monitor stay process identities. Superuser cannot waive `INV-*`.
- [ ] Replace Kali image default credentials / lock down SSH for non-dev use.
- [x] Agent tests for `JobProcessor` once execution exists.
- [ ] Integration tests for API + Mongo + RabbitMQ.
- [ ] Observability: structured logging, correlation id from Job through agent results.

### P6 — Remote Task / TaskStep catalog (future)

Tasks and TaskSteps are local Mongo blueprints today. Plan: download and update them from the internet so screening workflows stay current without hand-editing every command. `Task.Version` (semver) is the integrity field for comparing local vs catalog copies.

- [x] Add `Task.Version` (semver, default `1.0.0`) to domain, seed, table normalize-on-write, API create/update, list/editor UI, and version lookup queries (`GetByIdAndVersion`, `GetByVersion` + HTTP routes).
- [x] Settings page Update panel prototype: catalog URL, list installed task versions, check/download buttons (no remote I/O yet; does not mutate Mongo).
- [x] Move Licenses UI onto Settings; `/licenses` redirects to `/settings#licenses`.
- [x] Move Users UI onto Settings; `/users` redirects to `/settings#users`.
- [ ] Define remote catalog source (URL/feed) and package format for Task + TaskStep payloads (including `Command`, env defaults, and `Version`).
- [ ] Sync service or API path to download new Tasks/TaskSteps and update existing local rows in `tasktable` / `tasksteptable` when catalog `Version` is newer.
- [ ] Wire Settings Update panel to real sync; show sync status / last update.
- [ ] Preserve job immutability: catalog updates must not rewrite `Command` (or other fields) on already-created JobSteps; only future jobs use the updated blueprints.
- [ ] Document catalog auth, trust, and rollback (how to pin or revert a blueprint version) in this file when implemented.

## Working agreement

1. Read `requirements.md` (contract) and this file (implementation map) before scaffolding new projects or endpoints.
2. After implementing a backlog item, mark it done here and set the matching `REQ-*` status in `requirements.md` in the same change.
3. When you add a domain field, collection, queue, or route, document it in the matching section above.
4. Prefer small vertical slices (domain → db → api → test → optional UI) over large unfinished layers.
5. Never violate `INV-*` invariants in `requirements.md` (blueprint vs snapshot, no Command on job-create, codec order, single-threaded agent, roles do not waive invariants).
