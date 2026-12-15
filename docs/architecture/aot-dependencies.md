# Native AOT dependencies

Every third-party package Foundry ships must survive Native AOT. `spikes/AotDependencies` exercises each risky dependency on reference files of this repository,
published Native AOT for linux-x64 with `TreatWarningsAsErrors`, `IlcTreatWarningsAsErrors` and `IsAotCompatible`.
It prints `OK <name>` or `FAIL <name>: reason` per dependency and exits non-zero on any failure.
`bash scripts/aot-check.sh` publishes it and runs the binary (CI job `dotnet`). No warning is suppressed.

| Dependency | AOT | Warnings seen | Choice / alternative |
| --- | --- | --- | --- |
| Microsoft.OpenApi + Microsoft.OpenApi.YamlReader (OpenAPI 3.0 and 3.1) | ✅ | none (build and ILC) | Chosen to read OpenAPI. Read `order-api-1.3-compatibility` (3.0.3) and `hostile/F.yaml` (3.1.0): no diagnostic error, version read as 3.x, paths and operations walked. The 3.1 file is small and uses no 3.1-only feature; richer 3.1 documents are covered by the adapter tests. 3.x of the package exists (3.11.1); Foundry stays on 2.x, moving to 3.x is a later decision. |
| YamlDotNet RepresentationModel | ✅ | none | Used for YAML trees (`YamlStream`, no reflection deserializer). Also the ready fallback for OpenAPI: the hand-written walk of 3.0 and 3.1 paths and operations passes in AOT. |
| JsonSchema.Net (2020-12) | ✅ | none | Validates and rejects examples against the `Order` schema of a contract (YAML tree converted to JSON by hand). `Evaluate` takes a `JsonElement`. |
| Gherkin (NuGet) | ✅ | none | Parses `flow-binding.feature` (English keywords, French text, Background, scenarios). |
| Grpc.AspNetCore + Google.Protobuf + Grpc.Tools + Grpc.Net.Client (OTLP traces) | ✅ | none | The repository's OTLP protos compiled by Grpc.Tools; Kestrel on a random port; one `ExportTraceServiceRequest` through gRPC (HTTP/2) and one OTLP/HTTP protobuf body (`POST /v1/traces`) over HTTP/2 and over HTTP/1.1, as real exporters send it, received and decoded. |
| Microsoft.AspNetCore.Authentication.JwtBearer | ✅ | none | Keys found by OIDC metadata discovery over HTTP/1.1 (`/.well-known/openid-configuration` then `jwks_uri`, as with Keycloak); token signed in process with `JsonWebTokenHandler`, validated by the JwtBearer handler (401 without token, 200 with it). Set `MapInboundClaims = false` to keep the `sub` claim name. |
| System.CommandLine | ✅ | none | Parses a command with an option (`RootCommand`, `Command`, `Option<T>`, `GetValue`). |
| Microsoft.Data.Sqlite (bundled native SQLite) | ✅ | none | Local SQLite file: a transaction, write-ahead logging, full-text search (FTS5). The native library ships beside the binary. Chosen for the state of an instance in `sqlite` mode; the spike also runs Foundry's SQLite adapters natively. |
| Dapper + Dapper.AOT | ✅ | none | Queries and commands mapped at build time (interceptors, `[module: DapperAot]`): filtered query, update, scalar. A list of parameter objects is not expanded into several executions: one call per row. Chosen with Microsoft.Data.Sqlite for the state in SQLite. An `Execute` given a transaction is not intercepted, so Dapper's reflection reaches the binary and ILC fails (IL2104, IL3053): such writes go through a `SqliteCommand`. |
| Npgsql (slim data source) + Dapper.AOT | ✅ | none | Chosen for the state of an instance in `postgresql` mode. `NpgsqlSlimDataSourceBuilder`, without `EnableDynamicJson` nor any plugin: no dynamic type is in play. With `FOUNDRY_SPIKE_POSTGRESQL` naming a server (a libpq URI of a role allowed to create a database), the spike runs natively the version read from `information_schema`, an upsert `ON CONFLICT` in a transaction under `pg_advisory_xact_lock`, a full-text search (`tsvector @@ tsquery`) and a mapped row, then applies the chart's PostgreSQL schema to a database of its own and runs Foundry's PostgreSQL adapters on it; without it the publication alone is checked and the run prints `SKIP PostgreSQL`. As with SQLite, the writes in a transaction go through an `NpgsqlCommand`. A row type Dapper.AOT maps must be `internal` or `public`: a `private` one is left to reflection (DAP017). |

## Rejected

- **EF Core with SQLite or PostgreSQL**: runs in Native AOT only with a compiled model and precompiled queries, and still reports trimming and AOT warnings (the `DbContext` constructor itself is marked), no `EnsureCreated` nor migrations, no dynamically composed queries, entities must not be sealed. Microsoft labels it experimental and advises against production.
- **linq2db**: publishes with warnings and fails at start-up.

## Reading the result

- Every dependency is ✅, so no alternative is needed. The only fallback kept in the spike is the YamlDotNet walk for OpenAPI, as a safety net.
- For third-party assemblies, ILC collapses the trimming warnings of each assembly into one (IL2104 / IL3053) instead of listing them;
  the script fails on those too. The runtime checks above add the proof that the code paths Foundry needs survive trimming. Each production project that adds one of
  these packages keeps `IsAotCompatible` on, so a new warning fails the build.
- Not covered by the spike: large 3.1 documents with external `$ref` resolution, JSON Schema `$ref` across files, gRPC streaming. They are proven by the tests of the features that need them.
- Versions are pinned centrally in `Directory.Packages.props`, never in this page.
