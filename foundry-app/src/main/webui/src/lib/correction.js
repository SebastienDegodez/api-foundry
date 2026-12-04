// The corrected version of an audited contract (PRD §19, Audit des contrats,
// zone 4, and Prévisualisation avant PR, zone 3; E1.9, E1.15), read from the
// HTTP resources: the page shows the patch Foundry computed, it never edits a
// contract itself.

import { AUDITS } from './audit.js';

export function correctionPath(key) {
  return `${AUDITS}/correction?contract=${encodeURIComponent(key)}`;
}

// The pull request of the patch the preview showed: its digest goes with it, and
// a correction that changed since is refused.
export function correctionPullRequestPath(key, digest) {
  return `${AUDITS}/correction/pull-request?contract=${encodeURIComponent(key)}&digest=${encodeURIComponent(digest)}`;
}

// Zone 3 of the preview: the diff cut into hunks, each with `context` unchanged
// lines around its changes and a header `@@ -24,7 +24,7 @@` as git writes it.
export function hunks(diff, context = 3) {
  const numbered = [];
  let before = 0;
  let after = 0;
  for (const line of diff) {
    if (line.kind !== 'ADDED') before += 1;
    if (line.kind !== 'REMOVED') after += 1;
    numbered.push({ ...line, before, after });
  }
  const changed = numbered.map((line, index) => (line.kind === 'UNCHANGED' ? -1 : index)).filter(index => index >= 0);
  const groups = [];
  for (const index of changed) {
    const last = groups[groups.length - 1];
    if (last && index - last.to <= 2 * context + 1) {
      last.to = index;
    } else {
      groups.push({ from: index, to: index });
    }
  }
  return groups.map(group => {
    const lines = numbered.slice(Math.max(0, group.from - context), Math.min(numbered.length, group.to + context + 1));
    const first = lines[0];
    const start = side => (first.kind === (side === 'before' ? 'ADDED' : 'REMOVED') ? first[side] + 1 : first[side]);
    const count = kind => lines.filter(line => line.kind !== kind).length;
    return {
      header: `@@ -${start('before')},${count('ADDED')} +${start('after')},${count('REMOVED')} @@`,
      lines,
    };
  });
}

// One line of a hunk as a unified diff writes it: « + description: … ».
export function hunkLine(line) {
  return `${{ ADDED: '+', REMOVED: '-', UNCHANGED: ' ' }[line.kind]} ${line.text}`;
}

// « Why each change »: the rule's message filled with its arguments, the place,
// then what changed or why it was left as it is.
export function reason(label, labels, correction) {
  const pattern = labels[`ui.audit.rule.${correction.rule}`] ?? correction.rule;
  const message = pattern.replace(/\{(\d+)\}/g, (_, at) => correction.arguments[Number(at)] ?? '');
  const place = correction.places > 1 ? label('ui.audit.where.operations', correction.places) : correction.site;
  const outcome = correction.outcome === 'corrected'
    ? label(`ui.correction.change.${correction.rule}`, correction.correction)
    : label(`ui.correction.reason.${correction.outcome}`);
  return { message, place, line: correction.line, outcome, corrected: correction.outcome === 'corrected' };
}

// Zone 4 of the Audit screen: « Keeps the structure, fixes 2 of 4 findings ».
export function fixSummary(label, preview) {
  if (!preview) {
    return label('ui.correction.propose.pending');
  }
  return label('ui.correction.propose.detail', preview.corrected, preview.corrections.length);
}

// The rules whose findings the correction changes, once each, for the chip
// « Proposed by audit.references v1 · audit.error-responses v1 ».
// The classification cites its algorithm too (E1.12): « … · diff.classifier v1 ».
export function proposedBy(preview) {
  const algorithms = preview.corrections.filter(correction => correction.outcome === 'corrected')
    .map(correction => correction.citation);
  if (preview.compatibility) {
    algorithms.push(preview.compatibility.algorithm);
  }
  return [...new Set(algorithms)].join(' · ');
}

// The name the corrected contract is downloaded under: its own file name.
export function correctedFileName(path) {
  return path.split('/').pop() || 'openapi.yaml';
}

// The field a change of compatibility is about, as a person reads it (E1.14):
// « customer.email » in a body, « limit (query) » for a parameter,
// « X-Count (header) » for a response header, « body » for the body itself,
// « payment(Paypal).email » under an alternative of oneOf or anyOf.
export function changedField(label, location) {
  const [place, ...names] = location;
  if (place === 'body') {
    return names.length ? alternativesNamed(names).join('.').replaceAll('.[]', '[]').replaceAll('.(', '(')
      : 'body';
  }
  if (place === 'header' && names.length) {
    return label('ui.compatibility.header', names.join('.'));
  }
  return names.length ? label('ui.compatibility.parameter', names.join('.'), place) : (place ?? '');
}

// The place of an alternative, « [oneOf] › Paypal », written « (Paypal) ».
function alternativesNamed(names) {
  return names.flatMap((name, rank) => (ALTERNATIVE.test(name) ? []
    : ALTERNATIVE.test(names[rank - 1] ?? '') ? [`(${name})`] : [name]));
}

const ALTERNATIVE = /^\[(?:oneOf|anyOf)\]$/;

// One change classified by diff.classifier v1 (zone 3): what changed, where,
// and its verdict: « PAID removed from status · GET /orders/{orderId} ·
// response 200 · Breaking ».
export function compatibilityChange(label, change) {
  const location = change.kind === 'alternative' ? change.location.slice(0, -2) : change.location;
  const text = label(`ui.compatibility.change.${change.kind}.${change.sign}`, change.value,
    changedField(label, location), change.part);
  const part = change.part === 'request' ? label('ui.compatibility.request')
    : change.part ? label('ui.compatibility.response', change.part) : '';
  const where = [change.operation, change.kind === 'response' ? '' : part].filter(Boolean).join(' · ');
  return { text, where, verdict: change.verdict, label: label(`ui.compatibility.verdict.${change.verdict}`) };
}

// The version line of the compatibility: « version 1.3.0 → 2.0.0 suggested »,
// or why none is suggested.
export function suggestedVersion(label, compatibility) {
  if (compatibility.compatibility === 'unavailable') {
    return label('ui.compatibility.unavailable');
  }
  return compatibility.suggestedVersion
    ? label('ui.compatibility.version', compatibility.currentVersion, compatibility.suggestedVersion)
    : label('ui.compatibility.noVersion', compatibility.currentVersion);
}

const SEVERITY = ['compatible', 'risky', 'breaking'];

// The mark of a verdict, as the Audit screen marks a level: ✕ breaking,
// ! risky for clients, ✓ compatible.
export function verdictMark(verdict) {
  return { breaking: '✕', risky: '!' }[verdict] ?? '✓';
}

// The field of one row of the field-level differences (PRD §19, Détail d'un
// écart, zone 2): « request · customer.email », « 201 · status »,
// « response 201 » for a response itself, « operation » for the operation.
export function differenceField(label, change) {
  if (change.kind === 'operation') {
    return label('ui.differences.operation');
  }
  if (change.kind === 'response') {
    return label('ui.compatibility.response', change.part);
  }
  const location = change.kind === 'alternative' ? change.location.slice(0, -2) : change.location;
  const part = change.part === 'request' ? label('ui.compatibility.request') : change.part;
  return [part, changedField(label, location)].filter(Boolean).join(' · ');
}

// What the current and the proposed contract say of that field: the fact the
// change is about on the side that holds it (« required », « enum value
// SHIPPED »), what holds instead on the other side (« optional »).
export function differenceSides(label, change) {
  const fact = label(`ui.differences.fact.${change.kind}`, change.value);
  const absent = label(`ui.differences.absent.${change.kind}`, change.value);
  return change.sign === 'removed' ? { contract: fact, proposed: absent } : { contract: absent, proposed: fact };
}

// Zone 1 and 2 of the field-level differences: one block per operation, in
// the order of the classification, with its worst verdict for the chip next to
// its title (« POST /orders ✕ Breaking ») and one row per classified change.
export function fieldDifferences(label, compatibility) {
  const operations = new Map();
  for (const change of compatibility?.changes ?? []) {
    const rows = operations.get(change.operation) ?? [];
    rows.push({ field: differenceField(label, change), ...differenceSides(label, change), verdict: change.verdict,
      label: label(`ui.compatibility.verdict.${change.verdict}`) });
    operations.set(change.operation, rows);
  }
  return [...operations].map(([operation, rows]) => {
    const verdict = rows.map(row => row.verdict).reduce((worst, next) =>
      (SEVERITY.indexOf(next) > SEVERITY.indexOf(worst) ? next : worst));
    return { operation, verdict, label: label(`ui.compatibility.verdict.${verdict}`), rows };
  });
}

// Zone 5 of the preview, « Checks before opening »: the checks of E1.10 run on
// the fixed contract and the pull request text, each with its result and, when
// it did not pass, what it found. A correction carries no APIExamples file, so
// the checks that read only those files pass with nothing to read: they are
// « Not applicable », never « Passed ».
const ON_EXAMPLE_FILES = ['api-examples-v1alpha1', 'operation-keys', 'arazzo-1.1', 'ai-file-flagged'];

export function correctionChecks(label, checks) {
  return (checks?.checks ?? []).map(check => {
    const applicable = !(ON_EXAMPLE_FILES.includes(check.check) && check.outcome === 'passed');
    return {
      check: check.check,
      name: label(`ui.correction.check.${check.check}`),
      outcome: applicable ? check.outcome : 'not-applicable',
      result: applicable ? label(`ui.preview.outcome.${check.outcome}`) : label('ui.correction.check.notApplicable'),
      mark: applicable ? { passed: '✓', failed: '✕' }[check.outcome] ?? '!' : '–',
      findings: check.findings.map(finding => [finding.path, finding.detail].filter(Boolean).join(' · '))
    };
  });
}
