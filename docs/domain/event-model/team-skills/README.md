# Team skills and agents

The company and each team version their skills and agents next to their configuration; the AI a team space allows applies them when it fills a gap, and each value it produced names the skill and the commit it was read at. A skill that is not well formed is refused, naming its file, and the generation goes on without it. A skill acts only through the AI: without AI, it is never read for a generation (E4.1, answer of 2026-11-15; PRD §10, §11 Isolation, §11 Audit, §14 « Skills et agents »).

Contexts: [Team context](../teamcontext.md) (reads the skills, refuses the malformed ones), [Test design](../design.md) (asks the AI with them, cites them in the origin of a value, journals them). Tactical design: [teamcontext.md](../../../architecture/teamcontext.md) § Published contract (`ITeamSpaceSkills.SkillsOf`) and § Gateway (`ITeamSkillFilesGateway`), [design.md](../../../architecture/design.md) § Gateways (`IAiEngineGateway`: `AiQuestion` with its skills). Builds on [AI gap filling](../ai-gap-filling/README.md) and [AI provider administration](../ai-provider-administration/README.md). PRD: E4.1, §10, §11 Isolation, §11 Audit, §19 (Contexte, zone 5).

```mermaid
timeline
  title Team skills and agents
  section Command
    SkillsOf : Query from Test design, raises no event
    GenerateExamples : asks the AI with the skills, cites the skill and its commit in each value it produced
    ListTeamSkills : Query, raises no event
  section Event
    AiCalled : journaled with the skills sent
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    TeamSkills : the skills accepted and those refused, each with its file
    ProposalReview : values traced to the AI, the skill and its commit
```

## Where skills and agents live, and their format

- **Company**: `<team spaces directory>/.foundry/skills/`, read by every team space; no team space can be named `.foundry` (a `TeamSpaceId` starts with a letter or a digit), so no team writes there.
- **Team**: `<team spaces directory>/<team space>/.foundry/skills/`, read by that team space only (§11 Isolation).
- **A skill** is a folder `<name>/SKILL.md`; **an agent** is a file `<name>.agent.md`. Both are Markdown opening with a YAML front matter between two `---` lines: `name` (lower-case letters, digits and single `-`, at most 64, the name of its folder or file) and `description` (what it does, at most 1,024 characters); the Markdown after the front matter is its instructions (at most 6,000 characters). Any other key (`tools`, `model`, `mcp-servers`…) is ignored: a skill or an agent brings instructions, never a tool, a flag or a setting of the engine.
- **Version**: the commit the folder's checkout is at (`.git/HEAD` of the team space's folder, or of the team spaces directory for the company), read without running git: a branch's loose ref or its line in `packed-refs`, or a detached `HEAD`; 40 or 64 hexadecimal characters. A folder that is no checkout gives its skills no commit.

## Tell a generation the skills its team space applies

Context: Team context. Trigger: Test design, through the open host service `Foundry.Application.Shared.TeamContext`, once the AI is asked (a provider enabled for the team space, at least one gap).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ITeamSpaceSkills.SkillsOf` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `TeamSkills` | `Skills: list of TeamSkill (Name: SkillName, Scope: company or team, Kind: skill or agent, File: text, Description: text, Instructions: text, Commit: SkillVersion?)`, `Refused: list of SkillRefusal (Scope, File: text, Defect: SkillDefect)` |

Rules:

- Company skills first, then the team's, each in the order of their files' paths; only the first 64 entries of each `skills/` folder, in name order, are looked at (the others are ignored, with a warning); in it, a folder holding no `SKILL.md` and any other file is no skill.
- **A team file is untrusted.** Each file is opened once without following a symbolic link, only when it is a regular file of at most 64 KiB read within 2 seconds by one of two readers (a named pipe swapped in never blocks a generation nor piles up threads: once given up, its reader is released) in a folder whose real path stays in its own (company or team) `.foundry/skills/`; it must be UTF-8 and open with a front matter that is one YAML mapping of at most 4 KiB (aliases, nesting and size bounded). Otherwise it is refused `SkillFileNotReadable`.
- **A skill is refused, naming its file** (AC-03), with the first defect found: `SkillFileNotReadable`, `SkillNameMissing`, `SkillNameInvalid`, `SkillNameNotItsFile`, `SkillDescriptionMissing`, `SkillDescriptionTooLong`, `SkillInstructionsMissing`, `SkillInstructionsTooLong`, `SkillHoldsControlCharacter` (a control character other than a line feed or a tab, which would stop the engine's command line), `SkillHoldsSecret` (a line of its description or of its instructions giving a value on that line to a credential name, `apiKey: sk-…`, `**API key**: sk-…`, `export GITHUB_TOKEN=ghp_…`, a table row `| token | abc |`, as `CredentialName` of the shared kernel reads it: no secret is ever sent to a provider nor shown. Only the name of at most three words before the line's first `:` or `=`, within its first 128 characters, is read, in linear time; a rule such as `Password policy: 12 characters` is refused too, and is written without the colon), `SkillNameTaken` (a company skill keeps its name: a team cannot replace it), `SkillsBeyondBound` (beyond 20 skills, or 12,000 characters of names, descriptions and instructions all together: whatever is kept fits in the prompt, so every skill cited or journaled was sent). The others are kept: a refusal never stops a generation.
- Never a refusal of the query: a missing folder reads as no skill.

Observed: `TeamSkills.Skills` (`acme-contract-numbers`, company; `payments-iban-rules`, team, commit `a41f9c2…`), `TeamSkills.Refused` (`.foundry/skills/broken-skill/SKILL.md`, `SkillDescriptionMissing`).

## Apply the skills when the AI fills a gap

Context: Test design. Same trigger and fields as [Fill a gap with the AI the team space allows](../ai-gap-filling/README.md#fill-a-gap-with-the-ai-the-team-space-allows).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `AiCalled` | as in [AI provider administration](../ai-provider-administration/README.md#fill-a-gap-only-with-a-provider-enabled-for-the-team-space), `Skill` naming the skills sent |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | `Items[].Values: list of (Path: text, Value: text, Origin: text)` |

Rules:

- **Only through the AI.** The skills are read only when the AI is asked: a team space without AI, with a provider not enabled for it, or whose design has no gap, never reads them.
- **Sent with the gaps.** The `IAiEngineGateway` gateway is asked once, with the gaps (unchanged: never a value) and every accepted skill: its name, description and instructions. Foundry's instructions come first and say that a skill sets rules for the values only: it never changes the answer's format, and the engine runs as before (Copilot CLI with its shell and write tools denied, no tool allowed, its built-in MCP servers disabled; the prompt one argument). Each skill sits between `<<<` and `>>>` markers; any run of three or more `<` or `>` in its text is written as two, so it can neither close its block nor open another; a character that looks like one (`＜`, `‹`, `«`, `〈`…) counts as one, and a run broken only by invisible or combining characters (zero-width spaces, joiners, variation selectors) is still a run. The prompt stays bounded (40 KiB).
- **An answer names its skill.** Per gap, the answer is a value, as before, or `{"value": <value>, "skill": "<name>"}`. A value is checked against its field's schema as before; the skill it names is kept only when it is one of the skills sent, otherwise the value stays an AI value naming no skill.
- **Origin.** A value produced by a skill has the origin `ai <provider> <model> skill <name>@<commit>` (`ai copilot-cli gpt-4.1 skill payments-iban-rules@a41f9c2`, the commit's first 7 characters), `ai <provider> <model> skill <name>` when its folder is no checkout (AC-01, AC-02). It goes to the AI file flagged for review, as any AI value.
- **Journal.** `AiCalled.Skill` is `gap-filling` when no skill was sent, otherwise the skills sent, `<name>@<commit>` separated by `, `, at most 512 characters then `… and <n> more` (§11 Audit). A skill's instructions are never journaled.
- **Versioned.** Skills are read again at each generation: after a pull request changed a skill and the checkout moved, the next generation sends the new text and cites the new commit (AC-02).

Observed: `ProposalReview.Items[].Values` (`contractNumber` = `CT-2026-000123`, origin `ai copilot-cli gpt-4.1 skill acme-contract-numbers`; `iban`, origin `… skill payments-iban-rules@a41f9c2`), `AiCalled.Skill`, the `AiQuestion` the engine received (skills sent, `broken-skill` absent).

## Show the skills and agents of the team space

Context: Team context, for the Context screen (zone 5, « Skills and agents »). Trigger: a member of a team space opens the Context screen, which asks `GET /api/skills`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListTeamSkills` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `TeamSkillList` | `Skills: list of (Name, From: company or team, Kind: skill or agent, File, Description, Commit?)`, `Refused: list of (From, File, Reason)` |

Rules: the same reading as `ITeamSpaceSkills.SkillsOf`; the instructions are not shown. The screen lists each skill with where it comes from (« Company », « Team · .foundry/skills/ ») and its effect (its description), then each refused file with where it comes from and its reason in the person's language; it says that skills act only through the AI, and that they are not used when the team space uses no AI. Read only: a skill changes by pull request in the repository.

Observed: `TeamSkillList.Skills`, `TeamSkillList.Refused`.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Tell a generation the skills its team space applies | #88 AC-03 (E4.1) |
| Apply the skills when the AI fills a gap | #88 AC-01, AC-02 (E4.1, §11 Audit) |
| Show the skills and agents of the team space | #88 (Context screen, zone 5), AC-03 (E4.1) |
