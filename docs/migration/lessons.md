# Migration lessons

What the migration to .NET and React taught, so that the next screen or module does not learn it again.
One line per lesson, newest last.

| Where | Lesson |
| --- | --- |
| `webui/` | npm 11 crashes (`reading 'edgesOut'`) on vitest 5.1's peer set; `webui/.npmrc` sets `legacy-peer-deps=true`. |
| `webui/` | `@types/react-dom` 19.3 needs `@types/react` 19.3, not 19.2. |
| `webui/` | jsdom has no constructable stylesheets: the element falls back to a `<style>` tag in its shadow root. |
| `scripts/migration/` | Node 22 reads `node --test <directory>` as a module: pass the quoted glob `"scripts/migration/*.test.mjs"`. |
| `scripts/migration/` | `svelte2react` keeps each Svelte statement it cannot translate as a `TODO port` comment; top-level `const f = () =>` helpers are not extracted yet. |
| `scripts/migration/` | `java2cs` gets about 27% of the lines of a shared-kernel class exactly right and about 50% within a few characters (measured on the 37 `domain.shared` classes against the hand-finished C#); it is a head start for names, usings and docs, never a compiler. |
| `Foundry.Domain` | A Java record with a compact constructor cannot be a C# positional record: write a class or record with a constructor that validates, and hold the invariant as a reason code (`const string`), not the Java message. The script leaves the body as a `// TODO(java2cs)` comment; every such record was rewritten by hand. |
| `Foundry.Domain` | A Java enum with fields (`Forge`, `Language`, `ExamplesMode`, `PrimarySource`, `GlobWildcard`) becomes a `sealed` class with private constructor and static properties, not a C# enum; the script emits the enum and keeps the body commented. Keep each Java field count (FA001 allows 2; derive the rest, as `Forge.Identifier` from its display name). |
| `Foundry.Domain` | Java records hold `List` components with value equality; a C# record compares collections by reference. `ApiOwner` and `EnabledSpaces` override `Equals`/`GetHashCode` with `SequenceEqual`. |
| `Foundry.Domain` | Control-flow rules FA002 and FA003 reject what the script keeps from Java: `else`, a loop with an `if`, a `for` with a lambda holding a branch. Rewrite as LINQ, early returns or a ternary; `BitSet` loops became `Enumerable.Range(..).Where(..)`. |
| `Foundry.Domain` | The no-abbreviation rule reads type names too: `AlgorithmRef` is `AlgorithmReference`. Exceptions end with `Exception` (CA1710): `ApiOwnerUnknown` is `ApiOwnerUnknownException`, its `Reason` constant keeps the Java reason code. |
| `scripts/migration/` | `java2cs` turns every zero-argument `x()` into the property `X` when `x` is a record component of ANY converted file, so an interface method (`GlobToken.repeats()`) or a method with a body that shares the name must be excluded per file (it is: methods declared with a body or an abstract signature win); expect to fix the odd call site by hand. |
| `scripts/migration/` | `java2cs` does not handle: switch expressions, `Pattern`/`Matcher` (use `[GeneratedRegex]`, `matches()` is a full match so anchor with `^...$`), `Collectors`, `Stream.of/concat`, `IntStream`, `Map.of`/`Set.of`, `String.valueOf(null)` (gives `$"{x}"`, not `"null"`), `isEmpty()` on strings (becomes `.Count == 0`), single-line methods, interfaces implemented by enums. |
| `Foundry.Infrastructure` | The Java message files are embedded as they are (`EmbeddedResource` with a `LogicalName`) and read by `MessageBundle` (properties escapes, `{n}`, `{n,choice,..}`, `''`); no conversion script, so `i18n-sync.mjs` keeps checking the one copy both sides read. |
| `Foundry.UnitTest` | `Foundry.IntegrationTest` needs a running Docker daemon even for `--filter-namespace "*Architecture*"` (the assembly fixture starts the containers); start `dockerd` first on a machine where the socket is stale. |
| `Foundry.UnitTest` | `languages.feature` reaches Test design, Proposal and decision, and Team context in Java. A thin stand-in slice was tried and dropped: parity is proven only on the real aggregates. A `.feature` is linked in the story that ports everything its steps reach (here EP-013); only the message bundles (`Infrastructure/Messages`) are ported in EP-010-S01. |
| `scripts/migration/` | `java2cs` used to drop `equalsIgnoreCase` (a status such as `4xx` stopped matching) and to map `noneMatch` to `All`; now `string.Equals(.., OrdinalIgnoreCase)` and `NoneMatch` with a `TODO(java2cs)`. In a record body a component read before `.` now becomes its property. |
| `scripts/migration/` | A comment-stripping regex that treats the string `"/*"` as a comment start truncates the Java file silently (RepositoryScope lost its validation); compare the number of methods after any hand port. |
| `Foundry.UnitTest` | Reqnroll matches the step keyword type: a Java `@Given` reused as `And` after a When needs a dual `[Given]`/`[When]` attribute on the generated binding. |
| `Foundry.UnitTest` | The feature namespace must not equal a domain type name (`ContractAudit` clashed with the type: CS0118), so the folder is `ContractAudits`. |
| `Foundry.Application` | CA1716 flags the `Shared` namespace; `NoWarn` it in the csproj rather than renaming the Skraft folder. |
| `Foundry.Infrastructure` | `YamlDotNet.RepresentationModel` cannot hold duplicate keys or lines; the contract reader composes its own node tree from parser events (limits: depth 50, 10 collection aliases, 8M code points). |
| `Foundry.Infrastructure` | Identical SARIF needs Jackson's default pretty printer (`"k" : v`, `[ {`, `[ ]`, `{ }`, indent per object depth only, trailing newline); `JsonSchema.Net` validates it once the draft-04 `$schema` is rewritten to draft-07. |
| `webui/e2e` | `node e2e/messages-example.mjs` rewrites the labels of `foundry-api.yaml` even with `--help`. Microcks answers a query or path parameter only if it carries an example (else 400); a multipart body that uploads files is empty in Playwright's `postData()`, so check forms in adapter unit tests. |
| `scripts/migration/` | `svelte2react --lib` copies API paths and `FormData` builders into use cases: move them to the HTTP adapter by hand (and their test cases to the adapter test); the screen skeleton's ViewModel is only worth its state list. |
