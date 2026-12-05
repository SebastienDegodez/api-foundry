// Ported from foundry-app/src/main/webui/src/lib/patterns.js by scripts/migration/svelte2react.mjs
import type { PathDecision, PathPattern } from '../ports/FoundryApi';
import type { Label } from './labels';
// What the Sources screen shows of the path patterns (PRD §19, Sources, zone
// 2; E2.8, E2.12), read from the HTTP resources: the page writes what Foundry
// returns, it never names a path itself.

// Where the name of a parameter comes from: « contract Order API 1.3 »,
// « dictionary customers.csv », « segment before: carts », « a person's
// correction ».
export function origin(label: Label, parameter: { name?: string; origin: string; detail?: string | null }) {
  if (parameter.origin === 'previous-segment' && !parameter.detail) {
    return label('ui.sources.patterns.origin.previous-segment.none');
  }
  return label(`ui.sources.patterns.origin.${parameter.origin}`, parameter.detail);
}

// The status as a person reads it and the kind of its chip.
export function status(label: Label, pattern: Pick<PathPattern, 'status'>) {
  return { kind: pattern.status, text: label(`ui.sources.patterns.status.${pattern.status}`) };
}

// A decision of the journal: « karim corrected /orders/{orderId} into
// /orders/history », its time apart.
export function decisionText(label: Label, decision: Pick<PathDecision, 'decision' | 'pattern' | 'decider'> & { corrected?: string | null }) {
  return decision.decision === 'corrected'
    ? label('ui.sources.patterns.journal.corrected', decision.decider, decision.pattern, decision.corrected)
    : label('ui.sources.patterns.journal.confirmed', decision.decider, decision.pattern);
}

// Only a pattern still to confirm offers « Confirm ».
export function confirmable(pattern: Pick<PathPattern, 'status'>) {
  return pattern.status === 'proposed';
}

// A pattern a person kept fixed has nothing left to correct: no « Correct ».
export function correctable(pattern: Pick<PathPattern, 'status'> & { parameters: unknown[] }) {
  return pattern.status !== 'corrected' || pattern.parameters.length > 0;
}

// The time of a decision of the journal, to the second, in UTC: « 2026-04-02 09:30:15 UTC ».
export function decisionTime(decidedAt: string) {
  return decidedAt.replace('T', ' ').replace(/(:\d\d)(\.\d+)?Z$/, '$1 UTC');
}
