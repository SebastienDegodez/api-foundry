# Reference skills and agents (E4.1)

Skills and agents of a company and of two team spaces, as `FileSystemTeamSkillsTest` copies them under a team spaces
directory (`company/` becomes the directory's own `.foundry/skills/`):

- `acme-contract-numbers` (company): contract numbers in the house format `CT-2026-000123`;
- `payments-iban-rules` (payments-team): payment references;
- `reviewer.agent.md` (payments-team): an agent, its `tools` key ignored;
- `broken-skill` (payments-team): no description, refused `SkillDescriptionMissing`;
- `assets/` (payments-team): a folder without `SKILL.md`, no skill; `README.md` there: no skill either;
- `claims-only` (claims-team): never read for payments-team (§11 Isolation).
