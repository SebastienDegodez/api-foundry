import type { DeliveryCheck, DeliveryFinding, PreviewChange, PreviewFile, PullRequestText } from '../../shared/kernel/foundry';
import type { Label, Labels } from '../../shared/kernel/labels';
import { techniqueLabel, textOf } from '../../shared/kernel/labels';

// A check by its name in the language the person has now: written from its code, the name Foundry sent only for a code
// the page does not know.
export function checkName(label: Label, labels: Labels, check: Pick<DeliveryCheck, 'check' | 'name'>): string {
  return textOf(label, labels, `ui.preview.check.${check.check}`, check.name);
}

// A finding of a check the same way, written from its reason, its file and its detail.
export function findingText(label: Label, labels: Labels, finding: Pick<DeliveryFinding, 'reason' | 'message' | 'path' | 'detail'>): string {
  return textOf(label, labels, `ui.preview.finding.${finding.reason}`, finding.message, finding.path ?? '', finding.detail ?? '');
}

export type CheckLine = { check: string; name: string; outcome: string; failing: string[]; flagging: string[] };

// The checks of E1.10 as zone 5 of the preview shows them: what fails a check apart from what only flags it, so that a
// flag is never read as a failure.
export function checkLines(label: Label, labels: Labels, checks: DeliveryCheck[]): CheckLine[] {
  return checks.map(check => ({
    check: check.check,
    name: checkName(label, labels, check),
    outcome: check.outcome,
    failing: check.findings.filter(finding => finding.fails).map(finding => findingText(label, labels, finding)),
    flagging: check.findings.filter(finding => !finding.fails).map(finding => findingText(label, labels, finding))
  }));
}

// Who proposed the changes (zone 1 chips): each versioned algorithm once; a change without one is cited by its
// technique, « Nominal », so that the chip is never empty while examples leave.
export function proposers(labels: Labels, changes: Pick<PreviewChange, 'algorithm' | 'reason'>[]): string[] {
  return [...new Set(changes.map(change => change.algorithm || techniqueLabel(labels, change.reason)).filter(Boolean))];
}

// Whether a file is the one of the dispatchers: Foundry does not read the repository, whose own file it replaces whole.
export function isOfDispatchers(file: Pick<PreviewFile, 'path'>): boolean {
  return file.path.endsWith('.metadata.yaml');
}

// The status of a file that would leave (zone 2): added when the target holds none of its lines, modified otherwise; the
// file of the dispatchers may replace one.
export function fileStatus(file: Pick<PreviewFile, 'path' | 'removedLines'> & { diff: { kind: string }[] }): 'added' | 'modified' | 'replaced' {
  if (isOfDispatchers(file)) {
    return 'replaced';
  }
  return file.removedLines === 0 && file.diff.every(line => line.kind === 'added') ? 'added' : 'modified';
}

// How many operations the operation-keys check read: the operations of the changes, each once.
export function operationCount(changes: Pick<PreviewChange, 'operation'>[]): number {
  return new Set(changes.map(change => change.operation)).size;
}

// Whether no file of the proposal comes from an AI: the AI-file check found nothing to flag.
export function noAi(checks: Pick<DeliveryCheck, 'check' | 'findings'>[]): boolean {
  const ai = checks.find(check => check.check === 'ai-file-flagged');
  return Boolean(ai) && ai?.findings.length === 0;
}

// The checks of zone 5 that fail, by their names: while one fails, the pull request is not opened (E1.10, P-I5).
export function failedCheckNames(label: Label, labels: Labels, checks: Pick<DeliveryCheck, 'check' | 'name' | 'outcome'>[]): string[] {
  return checks.filter(check => check.outcome === 'failed').map(check => checkName(label, labels, check));
}

// Whether the title or body on screen differ from the ones Foundry holds: the pull request is opened with the text the
// person sees, so an edit not saved yet is saved first (E1.10, E1.5).
export function descriptionEdited(saved: PullRequestText, edited: PullRequestText): boolean {
  return saved.title !== edited.title || saved.body !== edited.body;
}
