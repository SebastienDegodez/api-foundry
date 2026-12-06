# Golden outputs of the Java CLI

Frozen by `scripts/migration/golden.sh` (EP-009-S05) from the reference contracts
of `foundry-cli/src/test/resources/reference`, to be replayed later against the
.NET CLI (same arguments, same team space `payments-team`: seed 4211, PR language `fr`).

| Folder | Content |
|---|---|
| `generate/<dataset>/report.fr.txt` | console report of `foundry generate --language fr`, then the exit code |
| `generate/<dataset>/files/` | the checked files written by `--out files` (`examples/*.examples.yaml`) |
| `generate/order-api-1.0/zip-entries.txt` | `--out zip`: sha256 and name of each archive entry (the ZIP bytes carry timestamps, so they are not stored) |
| `yaml-writer/cases.json` | 904 inputs (887 single examples, 17 structural cases) of the examples file and the YAML Jackson wrote for each (`scripts/migration/YamlWriterGolden.java`); replayed by `YamlApiExamplesWriterTests` |
| `openapi-reader/outlines.json` | for each of the 187 contracts (the 103 reference, hostile and legitimate contracts the Java tests read, and the 84 probes of `foundry-infrastructure/src/test/resources/openapi/reader-probes/`), the outline of what the Java contract reader (swagger-parser) reads: operations, parameters, bodies, responses, every schema, or `REFUSED` (`scripts/migration/ReaderOutline.java --freeze`, `--check`); compared by `SwaggerContractReaderTests` through `OpenApiOutline` |
| `audit/<name>.txt` / `.sarif` | console report (LANG forced), SARIF report and exit code of `foundry audit` |
| `cli/<command>-help.en.txt`, `.fr.txt` | `--help` of `review` (and each of its 8 subcommands), `traffic`, `divergences`, `workflows`, `correction`, `pr`; `cli/*-missing-*.txt`, `cli/*-not-a-number.en.txt` are their usage refusals (stderr) |
| `cli/instance/` | the instance commands against the Foundry instance simulated by Microcks (`foundry-instance.openapi.yaml`, `fixtures/`): `cases.txt` lists one command line per case, `<case>.txt` is its stdout, stderr, exit code and files written; replayed by `InstanceGoldenTests` |
| `cli/audit-help.en.txt`, `.fr.txt` | `foundry audit --help` in the JVM's language; `cli/audit-missing-contract.en.txt` is the refusal (stderr) of `foundry audit` without `--contract` |

Re-run: `scripts/migration/golden.sh` (add `--no-build` when `foundry-cli/target/foundry-cli.jar` is fresh);
running it twice gives no diff. Paths are normalised (`<work>`, `<repo>`).

## Not frozen

- HTTP responses of the web app (`foundry-app`): they need a running Quarkus and, for the
  imported contracts, Microcks (Testcontainers); the route list and the OpenAPI skeleton
  (`../foundry-api-java.yaml`) are frozen instead. To be recorded in M5 against Microcks.
- AI-gap-filling outputs and anything calling a forge or an LLM (simulated by Microcks later).
- `generate` with `microcks:` sources (the instance commands are frozen in `cli/instance/`, golden.sh needs Docker for them).
