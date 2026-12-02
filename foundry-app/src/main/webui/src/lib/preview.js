// The checks of E1.10 as zone 5 of the preview shows them: what fails a check
// apart from what only flags it, so that a flag is never read as a failure.
export function checkLines(checks) {
  return checks.map(check => ({
    name: check.name,
    outcome: check.outcome,
    failing: check.findings.filter(finding => finding.fails).map(finding => finding.message),
    flagging: check.findings.filter(finding => !finding.fails).map(finding => finding.message)
  }));
}
