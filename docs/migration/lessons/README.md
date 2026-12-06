# Migration lessons

What the migration to .NET and React taught, so that the next screen or module does not learn it again.

One file per epic or work stream, so that parallel pull requests do not edit the same file:

| File | Epics |
| --- | --- |
| [m0-m1.md](m0-m1.md) | M0 scaffold, M1 shared kernel and contracts, M7 React screens |
| [m2-mac.md](m2-mac.md) | M2 stories ported on the Mac (EP-011-S04 team settings…) |
| [m2-design-a.md](m2-design-a.md) | M2 Test design part A, the generation core (EP-011), and its names ([m2-design-names.md](m2-design-names.md)) |
| [m3-traffic.md](m3-traffic.md) | M3 traffic reception, OTLP and HAR (EP-012) |
| [m4-dotnet-idioms.md](m4-dotnet-idioms.md) | M4 Team context, Proposal and forges rewritten in idiomatic .NET (no JDK emulation) |
| [m5-host.md](m5-host.md) | M5 HTTP host, OIDC and the parity contract (EP-014) |
| [m6-cli.md](m6-cli.md) | EP-015 command line (`foundry audit`…) |
| [m6-adapters.md](m6-adapters.md) | M6 design adapters: OpenAPI reader, APIExamples writer, draws, declarations; the rule "use the .NET equivalent, never emulate Java" |
| [m7-react-fidelity.md](m7-react-fidelity.md) | M7 React page compared pixel by pixel with the Svelte one: scoped sheets, whitespace, page frame |

A new epic or work stream starts its own file (for example `m2-design-a.md`, `m3-traffic.md`, `m4-team-proposal.md`) with the same table (`| Where | Lesson |`, one line per lesson, newest last) and adds a row above.
