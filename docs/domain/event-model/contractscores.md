# Event model — Contract scores

Context: Contract scores (`contractscores`, Supporting). It holds no aggregate: the points of a contract are computed from its text by one grid,
and computed again when either changes.

The detailed behaviour lives in one folder per feature:

| Feature | Commands and queries of this context | Read Models | PRD |
| --- | --- | --- | --- |
| [Points of a contract](contract-score/README.md) | `ScoreContracts` (Command, at the end of each pass of the catalogue), `KeepContributions` (Command, then, for what Foundry and Microcks add), `ScoreContract` (Command, when its owner team opens the points of an API; same refusal as the queries), `AppraiseContract` (Query, the points of a contract not imported, for an agent and `foundry score`; refusals `NotAnInternalUser`, `ContractNotReadable`, `ContractNotSupported`), `ReadContractScore` (Query, the tab « Qualité » of the page of an API; refusal `NotAnInternalUser`), `ReadContractScores` (Query, the cards of the catalogue; same refusal), `ReadContribution` (Query, under the points of the contract; same readers, same refusal) | `ContractScoreViewModel`, `ContractScoresViewModel`, `ContributionViewModel` | none |
