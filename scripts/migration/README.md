# Migration scripts (Java to .NET + React)

Every pattern repeated twice during the migration becomes a script here, with a test and a line in this table.
Python scripts use the standard library only; run the tests with `cd scripts/migration && python3 -m unittest`.

| Script | Purpose | Output | Test |
|---|---|---|---|
| `inventory.py` | Per bounded context: domain/application classes, `.feature` folders, JAX-RS routes, Svelte screens, as a checklist with a summary table. Features and screens are attributed to a context by tables in the script (heuristic). | `docs/migration/inventory.md` | `test_inventory.py` |
| `golden.sh` | Builds the CLI (under `/home/user/wt/heavy.lock`) and freezes the Java `generate` (files, zip entries) and `audit` outputs for the reference contracts; run twice, no diff. See `docs/migration/golden/README.md` for what is not frozen. | `docs/migration/golden/` | run twice and `diff -r` |
| `routes2openapi.py` | Hand-generates an OpenAPI 3.0 skeleton from the JAX-RS resources (no smallrye-openapi in Java). Approximate: schemas are loose `type: object` with the Java DTO name in `x-java-type`, only `200` and `default` responses, headers and injected parameters ignored. Every route is listed. | `docs/migration/foundry-api-java.yaml` | `test_inventory.py` |
