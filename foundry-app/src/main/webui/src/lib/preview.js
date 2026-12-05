// The checks of E1.10 as zone 5 of the preview shows them: what fails a check
// apart from what only flags it, so that a flag is never read as a failure.
export function checkLines(checks) {
  return checks.map(check => ({
    check: check.check,
    name: check.name,
    outcome: check.outcome,
    failing: check.findings.filter(finding => finding.fails).map(finding => finding.message),
    flagging: check.findings.filter(finding => !finding.fails).map(finding => finding.message)
  }));
}

// The status of a file that would leave (zone 2): added when the target holds
// none of its lines, modified otherwise.
export function fileStatus(file) {
  return file.removedLines === 0 && file.diff.every(line => line.kind === 'added') ? 'added' : 'modified';
}

// How many operations the operation-keys check read: the operations of the
// changes, each once.
export function operationCount(changes) {
  return new Set(changes.map(change => change.operation)).size;
}

// Whether no file of the proposal comes from an AI: the AI-file check found
// nothing to flag.
export function noAi(checks) {
  const ai = checks.find(check => check.check === 'ai-file-flagged');
  return Boolean(ai) && ai.findings.length === 0;
}

// The checks of zone 5 that fail, by their names: while one fails, the pull
// request is not opened (E1.10, P-I5).
export function failedCheckNames(checks) {
  return checks.filter(check => check.outcome === 'failed').map(check => check.name);
}

// Whether the title or body on screen differ from the ones Foundry holds: the
// pull request is opened with the text the person sees, so an edit not saved
// yet is saved first (E1.10, E1.5).
export function descriptionEdited(saved, edited) {
  return saved.title !== edited.title || saved.body !== edited.body;
}
