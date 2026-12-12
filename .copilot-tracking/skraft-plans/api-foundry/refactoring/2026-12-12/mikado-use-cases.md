# Mikado: use cases that take no use case

Goal agreed with Sebastien (2026-12-12): no use case calls another use case, and each use case lives in the folder of
its feature; the known gaps of the architecture tests are empty. Ports are defined by their consumer (option B), may
read two contexts, carry no Gateway suffix (Gateway = external) and hold only the methods used.

```mermaid
graph TD
  G((Goal: the architecture tests exclude no use case))
  classDef observed fill:#2e7d32,stroke:#66bb6a
  classDef anticipated fill:#e65100,stroke:#ff9800,stroke-dasharray:5 5
  %% no-golden-master: the Gherkin suites, the unit tests and the architecture tests are the harness (all green on main)
```
