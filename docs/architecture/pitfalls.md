# Pitfalls

Traps met while building the .NET host, the CLI and the web UI; each one still applies to the code.
Build settings and the solution layout are in [solution.md](solution.md); dependency choices are in [aot-dependencies.md](aot-dependencies.md).

## Native AOT and trimming

- `System.Text.Json` source generation names type infos by simple name: two nested `ProposedValue` types fail with SYSLIB1031. Give nested views distinct names or set `TypeInfoPropertyName` (`Foundry.Api/Shared/FoundryJson.cs`).
- A source-generated context cannot carry an encoder, and the default one escapes `'` and every non-ASCII character. Set `UnsafeRelaxedJsonEscaping` on the HTTP JSON options. For enums, register `JsonStringEnumConverter<T>(JsonNamingPolicy.SnakeCaseUpper)` per enum, because `UseStringEnumConverter` writes PascalCase.
- With `RespectRequiredConstructorParameters`, a nullable constructor parameter of a stored DTO still needs `= null`, or reading fails when the field is missing (`StoredProposal`).
- Write YAML with YamlDotNet's `RepresentationModel` or `Emitter`, never its reflection serializer. `YamlStream.Load` recurses with no depth limit and refuses duplicate keys, so hostile input is measured on parser events first (`ContractGuard`, `YamlDocument`). Keep a scalar plain only if it matches a whitelist: a blacklist lets YAML 1.1 words (`y`, `no`, `<<`) through.
- Microsoft.OpenApi does not read `<<` merge keys, is quadratic on long `$ref` chains, and returns an explicit YAML `null` as `JsonNullSentinel`. Keep `LoadExternalRefs = false` and send every document through `ContractGuard`.
- A Native AOT binary cannot scan for types: register extensions explicitly (`RegisteredAlgorithmDeclarations`). Also, when a use case has several public constructors, give it an explicit DI factory: otherwise MS DI picks one silently at runtime.
- Dapper.AOT intercepts a call only when it can: an `Execute` given a transaction is left to Dapper's reflection, and ILC then reports the whole Dapper assembly (IL2104, IL3053) without naming the call. Check the interceptors with `-p:EmitCompilerGeneratedFiles=true` (one `InterceptsLocation` per call) and write such a call with a `SqliteCommand` (`SqliteStateDatabase.Write`). Dapper.AOT also leaves a call to reflection when a parameter's type comes from another source generator: a `var` holding `JsonSerializer.Serialize(…, SomeJsonContext.Default.T)` is unknown to it, so type that local `string` (`SqliteContractChangeJournal.Record`).
- Dapper.AOT leaves an `Execute` whose SQL is an upsert (`INSERT … ON CONFLICT … DO UPDATE`) to Dapper's reflection too, with the same IL2104 and IL3053: write it with `SqliteStateDatabase.Write` (`SqliteCatalogueStore`).
- Dapper.AOT leaves a call mapping a `private` row type to reflection (DAP017, an information, no warning): on the JIT runtime of a project that publishes Native AOT, the call then fails with « Dynamic code generation is not supported ». Declare the row type `internal`.
- PostgreSQL refuses `SELECT DISTINCT x … ORDER BY x COLLATE "C"` (42P10): the ordinal order of a list of team spaces is `GROUP BY x ORDER BY x COLLATE "C"`. Without `COLLATE "C"`, the order follows the collation of the database, not the ordinal one of the file and SQLite modes.
- `jsonb` rewrites a JSON document (spacing, key order): a document kept in PostgreSQL is `text`, so that the digest of « changed meanwhile » and the readings stay those of the file and SQLite modes.
- Npgsql takes no URI: the connection Secret holds a libpq URI (the form managed services give, the one Atlas reads), which `PostgresConnectionUri` turns into Npgsql settings. A refusal of that file names the setting, never its content.
- `InvariantGlobalization` is on (`Directory.Build.props`) and the chiseled image has no ICU: there is no Unicode normalization and culture APIs behave as invariant. Always pass `CultureInfo.InvariantCulture` or an ordinal comparison.

## Kiota and the C# compiler

- Kiota's C# makes no field required: a contract that requires one more field gives the same code, byte for byte. `KiotaMigration` marks the property `required` in the copy `foundry migrate` compiles.
- csc stops at the errors of declarations and reads no method body then: a type missing from one signature hides every other error. Keep the type, marked `[Experimental]`, and check with a witness (`FoundryWitness.txt`) that the bodies were read. `[Obsolete]` would not do: C# does not report it inside obsolete code.
- csc runs no analyzer once a method body does not compile, but it runs source generators: `Foundry.MigrationFixes`, which looks at the calls that no longer compile, is one, and generates nothing.
- csc reports once two diagnostics without a place whose rule and message are the same, whatever their properties: say in the message what tells them apart.
- `ErrorLog` (SARIF) keeps what `#pragma warning disable` silences, and an incremental build writes none: change an input to have a project compiled again.
- MSBuild escapes what a property function answers: a list of targets needs `[MSBuild]::Unescape`. Without a solution, `$(SolutionDir)` is `*Undefined*`, a pattern: the item it is in vanishes without a word.
- `File.Exists` is true for a link to nothing: ask `ResolveLinkTarget`.

## Text and regular expressions

- In .NET, `\d \w \s \b` are Unicode, and `IgnoreCase` makes `k` match the Kelvin sign (U+212A) even with `CultureInvariant`. When ASCII is meant, write `[0-9]` or use `char.IsAsciiDigit`. `SecretKind.AsciiBoundary` shows the boundary case.
- A multiline `$` stops only before `\n`. On CRLF text, write `[^\r\n]*` and `\r?$`, or captures end with `\r`.
- Write Foundry's own patterns as `[GeneratedRegex]` and make them unambiguous: `[0-9]+\.?[0-9]*` backtracks quadratically on long digit runs. User patterns go through `UserPattern`, which uses `NonBacktracking` when it can (look-arounds, back-references and atomic groups throw `NotSupportedException`) and has a 500 ms timeout.
- A stack overflow cannot be caught. Bound every recursion over user input (nesting depth of YAML, `$ref` and aliases).
- `CryptographicOperations.FixedTimeEquals` returns immediately when the lengths differ. Compare SHA-256 hashes of secrets instead (`ConfiguredTrafficTokens`).
- A record compares collections by reference, and so does `Assert.Equal` on a `ValueTuple` holding a list. Use `ValueList<T>` or override `Equals`/`GetHashCode`. `GetValueOrDefault` on `OrderedDictionary<,>` is ambiguous (CS0121), so use `TryGetValue`.

## Tests

- Run directly, the xUnit v3 test executable (`bin/Release/<framework>/Foundry.UnitTest`) takes its own flags (`-namespace`, `-class`); through `dotnet test` (Microsoft Testing Platform) use `--filter-namespace` / `--filter-class`. An `InlineData` string holding a lone surrogate arrives as U+FFFD, so build such strings in the test body.
- Reqnroll treats a step text containing `.`, `$`, `/` or `(` as a cucumber expression unless it is anchored `^…$`. An unanchored one fails every scenario of the assembly at binding time. An optional group that did not match gives "Parameter count mismatch", so bind both forms. An `And` after a `When` is a When, so put both `[Given]` and `[When]` on the step.
- A test folder named like a domain type (`PathPatternCatalog/`, `DivergenceFollowUp/`) creates a namespace that hides the type (CS0118/CS0104), so use the plural. Implicit usings bring in `System.Net.Http`, so alias the domain's `HttpMethod`.
- Testcontainers adds `host.testcontainers.internal` when the container is built. Call `ExposeHostPortsAsync` before that, or use `WithExtraHost(..., "host-gateway")` with the host bound on `0.0.0.0`. For a real port use `UseKestrel(port)` + `StartServer()`; `TestServer` does not enforce `RequestSizeLimit`. `WebApplicationFactory` takes the first host built in its execution context, so the OTLP receiver builds a bare `KestrelServer`.
- Do not bound memory with `GC.GetTotalMemory`, which counts the tests running in parallel. Use `GC.GetAllocatedBytesForCurrentThread()` after a warm-up. Give Stopwatch bounds 10x margins and mark latency facts `[Trait("Category", "Timing")]`.
- The receiver closes idle connections, so a pooled `HttpClient` POST that races the close gets a reset. Set `PooledConnectionIdleTimeout` below the server's read timeout. macOS refuses `Socket.ReceiveTimeout` on a closed socket, so wait with `Socket.Poll`.
- `FileAiUsageJournal` does not open a journal file last written (its real modification time) before the time asked: a test whose fake clock is ahead of the real one reads no call from the files. Ask from a time in the past.
- When a `PeriodicTimer` runs on a fake `TimeProvider`, it uses both `Change` and `CreateTimer`. `BackgroundService.StartAsync` returns before the timer exists, so the test must wait for it.

## Mutation testing

- Stryker.NET is pinned in `.config/dotnet-tools.json`: under the MTP runner, any other version maps no test to its mutants and reports a very low score. Run it through `scripts/mutation/mutation.sh` (`part <project> <n>` or `since <target>`). The pinned Stryker `--since` misreads every file as a test file in solution mode, so `since` runs project by project.
- `--since` leaves out mutants, not tests: Stryker still runs every test alone, once per project, to capture its coverage. `scripts/mutation/useful_tests.py` reads the report of `main` to give it only the tests that cover the change. It also names the mutants: every one of a changed source file and, elsewhere, those whose verdict a changed test may change. Without that list, one test that hangs during the coverage capture counts as covering everything, and brings back every mutant of the project when it is in a changed file. The survivors `main` already has in the unchanged files stay out of the score. A new test gets no credit for a survivor of an unchanged file that `main` does not show it covers, before the complete run of Sunday. A mutant of an unchanged file that `main` detects and that survives with these tests is tested again with those left out, and so is a survivor of a new file with the tests that name the users of its types. In a changed file, a useful test it misses leaves a mutant alive by mistake: check a surprising survivor with a run without `MAIN_REPORT`. A deleted test takes no verdict back before the complete run of Sunday.
- A static initialiser runs once per test process, so Stryker never activates the mutants inside it. Build codes and small lists on read (a property or a `switch`) and regexes as `[GeneratedRegex]`.
- Exception messages, log texts and `ToString` are excluded with `// Stryker disable once String : <reason>`. Never exclude behaviour.
- Stryker and Coverlet add namespaces to the assembly. The architecture rules skip them (`Architecture/Layer.cs`).

## Architecture tests and analyzers

- A collection expression with fixed elements into a `ValueList`, or a `params ReadOnlySpan` call (`string.Join(sep, a, b, c)`), emits `<>y__InlineArrayN`, which the core layer rules refuse. Use `new[] { a, b }.ToValueList()` or `+`. A `static readonly int[]` initializer emits a nested `<PrivateImplementationDetails>` type: write `x is 8 or 13` instead.
- FA002 (no `else`) and FA003 (one control level, a lambda counts as part of its body) call for early returns, ternaries, LINQ (`TakeWhile`, `OfType`) or a local function, which counts as a body of its own. CA1861 refuses constant array arguments, so use a `static readonly` field.
- The naming rules read type names: a fixed list of abbreviations (`spec`, `pr`, `ref`…), CA1711 (no `Dictionary`/`Flag` suffix), CA1710 (`…Exception`), CA1716 and CA1720 on public Infrastructure types. CA1859 refuses an interface-typed local, so call a default interface member through a generic `where T : IX`.
- The core may not use `System.IO`, so `StringReader` is not available: split lines with `Split(["\r\n", "\r", "\n"])`. Take bytes as `ReadOnlyMemory<byte>`, or as `Func<ReadOnlyMemory<byte>>` to read lazily. Use `TimeProvider` as the clock.

- FA001 (too many fields) counts `type.GetMembers()` only: it misses fields inherited from a source base class and primary-constructor parameters captured as state. Counting captures per operation would report `ValueComposer` and `GlobReader`, so the three tests of that gap in `TooManyFieldsAnalyzerTests` stay skipped until those types are split.
## Build

- On a shared machine, a build run under `flock` passes the lock to the MSBuild nodes and to `VBCSCompiler`, which keep it for minutes. Export `MSBUILDDISABLENODEREUSE=1` and pass `-p:UseSharedCompilation=false`.

## HTTP host and OTLP

- A cleartext `Http1AndHttp2` Kestrel endpoint speaks only HTTP/1.1, because there is no ALPN. `Http2PriorKnowledge` peeks for the HTTP/2 preface, sets the TLS features and needs `AllowAlternateSchemes`. Grpc.AspNetCore reads the whole message before the service runs, so `OtlpGrpc` is a raw HTTP/2 endpoint.
- Kestrel refuses a bad `Content-Length` (400) before the handler runs. Turn `MinRequestBodyDataRate` off so the receiver's own timeout answers 408. Set reason phrases through `IHttpResponseFeature.ReasonPhrase`.
- `UseExceptionHandler` with an `IExceptionHandler` needs `AddProblemDetails`. JwtBearer needs `MapInboundClaims = false` to keep `sub` and `groups`. Without an issuer, every `/api` call answers 401.
- Read forms with `ReadFormAsync` in the handler (no `IFormFile` binding, so no antiforgery). Past `RequestSizeLimit`, the read throws `InvalidDataException`, which `MultipartUpload` maps to 413. Route values decode `%20` but keep `%2F`.
- `TryAdd` keeps the first registration and `AddSingleton` the last, so composition order decides whether a real adapter or a placeholder wins.
- On Unix, `FileShare` takes a `flock`. A named pipe looks like a regular file, and opening it blocks, so check it with `StoreFiles.IsRegularFile`. A `SemaphoreSlim` released after `Dispose` throws, so do not dispose caps that in-flight calls may still release.

## Helm chart

- A Deployment switched from `RollingUpdate` to `Recreate` by an upgrade keeps the `rollingUpdate` the API server defaulted, and Kubernetes refuses it beside `Recreate`: render `rollingUpdate: null` with it.
- A Helm hook runs before the release's resources exist: what the schema Job mounts is a hook itself (its ConfigMap, at a lower weight) or exists before the install (the claim of the database). A chart reads only files under its own folder (`.Files.Get`), and a symbolic link to a folder outside it prints a warning at every command: the schema project lives in the chart.

## CLI

- System.CommandLine is used only to route commands. Help, version, response files and directives are switched off (`FoundryCli`), and `ArgumentScan` reads the raw tokens, because the library takes `--opt -h` as a value, reads `--opt:value` and swallows `[x]` as a directive. An `Option<bool>` needs `Arity = Zero`.
- Read files as bytes and decode them as strict UTF-8: `File.ReadAllText` drops a BOM and replaces invalid bytes.
- `System.Uri` accepts `ftp`, relative paths on Unix and a bare `http://`, so check the scheme and host (`HttpAddresses`). Argument exception messages end with ` (Parameter 'x')`, which `Refusals` strips.

## Web UI

- npm needs `legacy-peer-deps` (`webui/.npmrc`), and `@types/react-dom` must match `@types/react` to the minor version.
- jsdom has no constructable stylesheets, so `adoptStyles` falls back to a `<style>` element. Inside the shadow root `:root` matches nothing: `shadowTheme` rewrites it to `:host`, and the page's tokens arrive by inheritance (`adoptPageTheme`).
- Every component sheet is wrapped in `@scope (<root>) to (<child roots>)` (`element/theme.ts`). `@scope` never matches its own root, so rules for the root use `:scope`. Form controls do not inherit `color`, so set `color: var(--ink)`, or they are unreadable in Deep Ink.
- JSX drops the whitespace between inline siblings written on separate lines. Write `{' '}`.
- An action handed to `act(() => …)` must return `void` (`run: () => void decide()`), or `act` becomes async and tests interleave. Key rows by index when two rows may show the same text.
- Screens stay mounted when hidden, so ids can repeat: scope e2e selectors under the screen's section. `postData()` is empty for multipart and `Blob` bodies, so check the bytes in adapter unit tests. A range input normalises its value, so assert the `<output>`.
- The Microcks mock (`e2e/foundry-api.yaml`) answers a parameter only if it has an example, with the same name as the response example (otherwise 400 or 404). It turns a YAML alias into a plain scalar and silently drops an `examples:` key at the wrong level. It sends no `Content-Disposition`. Leave free-form query parameters undeclared.
- `MessageBundle` reads `.properties` with MessageFormat rules (`''`, `{n}`, `choice`), while `Raw` returns the text as written. `scripts/i18n-sync.mjs` checks that every language has the same keys.
