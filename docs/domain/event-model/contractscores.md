# Event model — Contract scores

Context: Contract scores (`contractscores`, Supporting). It holds no aggregate: the points of a contract are computed from its text by one grid,
and computed again when either changes.

The detailed behaviour lives in one folder per feature:

| Feature | Commands and queries of this context | Read Models | PRD |
| --- | --- | --- | --- |
| [Points of a contract](contract-score/README.md) | `PlanScorings` (Command, at the end of each pass of the catalogue), `RunScorings` (Command, then and every minute), `KeepContributions` (Command, at the end of each pass, for what Foundry and Microcks add), `RestartScoring` (Command, « Relancer », for the owner team; same refusal as the queries), `ListAgentFindings` (Query, what the contracts of a team space lack for an agent, for its members; refusal `NotATeamSpaceMemberException`), `AppraiseContract` (Query, the points of a contract not imported, for an agent and `foundry score`; refusals `NotAnInternalUser`, `ContractNotReadable`, `ContractNotSupported`), `ReadContractScore` (Query, the tab « Qualité » of the page of an API; refusal `NotAnInternalUser`), `ReadScoring` (Query, whether these points are those of the last contract; same refusal), `ReadContractScores` (Query, the cards of the catalogue; same refusal), `ReadContribution` (Query, under the points of the contract; same readers, same refusal) | `ContractScoreViewModel`, `ScoringViewModel`, `ContractScoresViewModel`, `ContributionViewModel` | none |
