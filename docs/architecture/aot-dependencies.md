# Native AOT dependencies

Every third-party package Foundry ships must survive Native AOT. Two native runs prove it, both in `bash scripts/aot-check.sh` (CI job `aot`):
the `foundry` command line (audit, generate, merge) on the reference contracts, and `tests/Foundry.AotCheck` for what the command line does not reach
(the HTTP host's gRPC and JwtBearer, OpenAPI 3.1, the stores in SQLite and PostgreSQL). Both are published Native AOT for linux-x64 with `TreatWarningsAsErrors`, `IlcTreatWarningsAsErrors` and `IsAotCompatible`.
The check prints `OK <name>` or `FAIL <name>: reason` per check and exits non-zero on any failure. No warning is suppressed; [two methods of one package](#the-one-exception) are removed from the command line.

| Dependency | AOT | Warnings seen | Choice / alternative |
| --- | --- | --- | --- |
| Microsoft.OpenApi + Microsoft.OpenApi.YamlReader (OpenAPI 3.0 and 3.1) | ✅ | none (build and ILC) | Chosen to read OpenAPI. 3.0 is proven by the native `foundry generate`; the check reads `hostile/F.yaml` (3.1.0): no diagnostic error, version read as 3.x, paths and operations walked. The 3.1 file is small and uses no 3.1-only feature; richer 3.1 documents are covered by the adapter tests. A 3.x major of the package exists; Foundry stays on 2.x, moving to 3.x is a later decision. |
| YamlDotNet RepresentationModel | ✅ | none | Used for YAML trees (`YamlStream`, no reflection deserializer), proven by the native `foundry generate` (APIExamples writer) and the design adapters of the check. |
| JsonSchema.Net (2020-12) | ✅ | none | Validates examples against the schemas of a contract, proven by the native `foundry generate` (its checks refuse a secret, exit code 2). `Evaluate` takes a `JsonElement`. |
| GraphQL-Parser | ✅ | none | Chosen to read the GraphQL schemas of the catalogue (`GraphQlSchemaDescriptions`): MIT, no dependency, about 600 kB in a native binary. The check reads the schema of the docker compose sample up to the call a person copies, and has a million nested lists refused by its depth limit. Alternative left out: a reader of our own, about 400 lines. |
| Google.Protobuf (contracts of the gRPC services) | ✅ | none | Chosen to read the descriptor Microcks keeps of a `.proto` file (`GrpcDescriptions`): BSD-3-Clause, no dependency, 1.8 MB in a native binary that did not have it. The check reads the descriptor a real Microcks 1.16.0 made up to the `grpcurl` command a person copies, and has a thousand nested messages refused by its depth limit. Alternative left out: protobuf-net.Reflection (Apache-2.0), which reads the text of the file with many trimming warnings, 3 MB more, and stops the process on 20,000 nested messages. |
| Gherkin (NuGet) | ✅ | none | Read by Foundry's `GherkinScenarioReader` in the check's design adapters (`flow-binding.feature`). |
| Grpc.AspNetCore + Google.Protobuf + Grpc.Tools + Grpc.Net.Client (OTLP traces) | ✅ | none | The repository's OTLP protos compiled by Grpc.Tools; Kestrel on a random port; one `ExportTraceServiceRequest` through gRPC (HTTP/2) and one OTLP/HTTP protobuf body (`POST /v1/traces`) over HTTP/2 and over HTTP/1.1, as real exporters send it, received and decoded. |
| Microsoft.AspNetCore.Authentication.JwtBearer | ✅ | none | Keys found by OIDC metadata discovery over HTTP/1.1 (`/.well-known/openid-configuration` then `jwks_uri`, as with Keycloak); token signed in process with `JsonWebTokenHandler`, validated by the JwtBearer handler (401 without token, 200 with it). Set `MapInboundClaims = false` to keep the `sub` claim name. |
| System.CommandLine | ✅ | none | Proven by the native `foundry` command line itself (help and options against golden files). |
| Microsoft.Data.Sqlite (bundled native SQLite) | ✅ | none | Local SQLite file: a transaction, write-ahead logging, full-text search (FTS5). The native library ships beside the binary. Chosen for the state of an instance in `sqlite` mode; the check also runs Foundry's SQLite adapters natively. |
| Dapper + Dapper.AOT | ✅ | none | Queries and commands mapped at build time (interceptors, `[module: DapperAot]`): filtered query, update, scalar. A list of parameter objects is not expanded into several executions: one call per row. Chosen with Microsoft.Data.Sqlite for the state in SQLite. An `Execute` given a transaction is not intercepted, so Dapper's reflection reaches the binary and ILC fails (IL2104, IL3053): such writes go through a `SqliteCommand`. |
| Npgsql (slim data source) + Dapper.AOT | ✅ | none | Chosen for the state of an instance in `postgresql` mode. `NpgsqlSlimDataSourceBuilder`, without `EnableDynamicJson` nor any plugin: no dynamic type is in play. With `FOUNDRY_AOT_CHECK_POSTGRESQL` naming a server (a libpq URI of a role allowed to create a database), the check runs natively the version read from `information_schema`, an upsert `ON CONFLICT` in a transaction under `pg_advisory_xact_lock`, a full-text search (`tsvector @@ tsquery`) and a mapped row, then applies the chart's PostgreSQL schema to a database of its own and runs Foundry's PostgreSQL adapters on it; without it the publication alone is checked and the run prints `SKIP PostgreSQL`. As with SQLite, the writes in a transaction go through an `NpgsqlCommand`. A row type Dapper.AOT maps must be `internal` or `public`: a `private` one is left to reflection (DAP017). |
| Microsoft.OpenApi.Kiota.Builder (Kiota as a library, command line only) | ✅ with the exception below | 4, at 2 places of `Microsoft.OpenApi.ApiManifest` | Writes the typed clients inside `foundry`, with nothing to install; the server runs Kiota's official binary, out of its process. `KiotaLibraryTests` compares every file it writes with the binary's. |

## The one exception

Kiota's library brings `Microsoft.OpenApi.ApiManifest`, which reads and writes API manifests with reflection-based JSON at two places: a lambda of the static constructor of `AccessRequest`, and `Extensions.Load`. Each gives a trimming and an AOT warning, and no version of the package is free of them.

Foundry reads no API manifest. `src/Foundry.Cli/ApiManifest.Substitutions.xml` removes the body of these two methods from the native binary: they would throw if ever called, and there is nothing left to warn about. The warnings of every other method, of this package included, still fail the build.

- The exception covers these two methods alone. Another one is a decision of the maintainer, never a line added to this file.
- An update of the package that renames or fixes one of them fails the publication (`IL2009`): remove its line, or the whole exception.

## Rejected

- **EF Core with SQLite or PostgreSQL**: runs in Native AOT only with a compiled model and precompiled queries, and still reports trimming and AOT warnings (the `DbContext` constructor itself is marked), no `EnsureCreated` nor migrations, no dynamically composed queries, entities must not be sealed. Microsoft labels it experimental and advises against production.
- **linq2db**: publishes with warnings and fails at start-up.

## Reading the result

- Every dependency is ✅, so no alternative is needed.
- For third-party assemblies, ILC collapses the trimming warnings of each assembly into one (IL2104 / IL3053) instead of listing them;
  the script fails on those too. The runtime checks above add the proof that the code paths Foundry needs survive trimming. Each production project that adds one of
  these packages keeps `IsAotCompatible` on, so a new warning fails the build.
- Not covered by these runs: large 3.1 documents with external `$ref` resolution, JSON Schema `$ref` across files, gRPC streaming. They are proven by the tests of the features that need them.
- Versions are pinned centrally in `Directory.Packages.props`, never in this page.
