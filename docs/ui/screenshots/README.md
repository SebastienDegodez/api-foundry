# Screenshots

The PNGs without a `v2-` prefix come from the Playwright journeys of `foundry-app` (`target/screenshots`): Foundry
standalone, its own page. The `v2-` PNGs show the web component `<microcks-foundry host="microcks">` inside the
Microcks v2 shell, in its light and dark themes (1440 px wide, device scale factor 1, full page). They replay the
`/api/*` responses Foundry gave during the journey ITs, so their data is the data those tests assert.

## EP-003: contract audit, in the Microcks v2 shell

Recorded from `ContractAuditJourneyIT`, `ContractCorrectionJourneyIT`, `TeamAuditRulesJourneyIT` and
`ContractCompatibilityJourneyIT`. Each screen exists as `-light.png` and `-dark.png`.

| Screen | Shows |
| --- | --- |
| `v2-audit-contracts` | Audit list of `audit-team` (ruleset foundry v1): Order API 1.3 in Microcks and in git, Payment API 2.1 marked *common API*; the findings of Order API 1.3 and the Fix it card. |
| `v2-audit-contracts-fr` | The same audit in French. |
| `v2-audit-common-api` | API ownership in the audit list: own contracts next to the common Payment API 2.1, opened: no finding, nothing to fix. |
| `v2-audit-team-rules` | `payments-team` audits with its own ruleset `payments-team v3`: 1 rule disabled, OWASP security findings (API2:2023, API4:2023, API6:2023); every API is common to this team. |
| `v2-audit-team-rules-claims` | `claims-team v1` reads the same contract: the missing 4xx response is a warning, not an error. |
| `v2-audit-team-rules-context` | Context tab, Audit rules: the 14 rules of `payments-team v3` with their level, `audit.naming` disabled. |
| `v2-audit-team-rules-context-fr` | The same rules in French. |
| `v2-audit-correction-preview` | Correction preview of Order API 1.3 read in Microcks: diff of the finding lines only, why each change, compatibility *Risky for clients* 1.3 → 1.4, download only (not deliverable). |
| `v2-audit-correction-preview-fr` | The same preview in French. |
| `v2-audit-correction-pull-request` | The git contract `payments/order-api` corrected (+12 −0, six 400 responses) and its pull request opened on GitHub (#44). |
| `v2-audit-compatibility-breaking` | Contract compatibility: the correction of Shipping API 1.3.0 is *Breaking* (diff.classifier v1), alert and major version 2.0.0 suggested, with why each change breaks. |
| `v2-audit-compatibility-breaking-fr` | The breaking-change alert in French. |
