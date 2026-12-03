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
export function proposedBy(preview) {
  return [...new Set(preview.corrections.filter(correction => correction.outcome === 'corrected')
    .map(correction => correction.citation))].join(' · ');
}

// The name the corrected contract is downloaded under: its own file name.
export function correctedFileName(path) {
  return path.split('/').pop() || 'openapi.yaml';
}
