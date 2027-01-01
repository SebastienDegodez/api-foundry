// What waits for the team, the first thing the Overview says: the findings to handle on its contracts, then the examples to
// review. The findings come already counted from the app, which joins the audit, the traffic and what an agent lacks.
import type { OpenProposals } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { builtBy } from './overview';

export type WaitingFindings = {
  // Every part answered; one that did not answer; or some are still read.
  reading: 'pending' | 'complete' | 'partial';
  // Whether a contract was audited: without any, no finding does not mean nothing to handle.
  audited: boolean;
  total: number;
  // « 7 errors · 5 warnings ».
  levels: string;
  // The types that have findings, in the order of « Quality ».
  types: { type: string; name: string; count: number }[];
};

export type WaitingAction = 'findings' | 'quality' | 'audit';

export type Waiting = { title: string; action: WaitingAction | null; notes: string[] };

export const NO_FINDINGS_READ: WaitingFindings = { reading: 'pending', audited: false, total: 0, levels: '', types: [] };

// What the Overview read by itself: the open proposals, the proposed contracts still to decide and the changes of contracts agents propose, null when they could not
// be read; undefined while they are.
export type WaitingProposals = { examples: OpenProposals | null; contracts: number | null; evolutions: number | null };

// The title says it all in one sentence; at most one action follows it. Nothing is ever said to be done while a part of it
// could not be read.
export function waitingOf(label: Label, findings: WaitingFindings, proposals: WaitingProposals | undefined): Waiting {
  const notes = proposals ? [examplesNote(label, proposals.examples), zoneNote(label, 'ui.overview.contracts', proposals.contracts),
    zoneNote(label, 'ui.overview.evolutions', proposals.evolutions)].filter(note => note !== null) : [];
  if (findings.total > 0) {
    const partial = findings.reading === 'partial' ? [label('ui.overview.findings.partial')] : [];
    return { title: counted(label, 'ui.overview.findings', findings.total), action: 'findings', notes: [...partial, ...notes] };
  }
  if (findings.reading === 'pending' || !proposals) {
    return { title: label('ui.overview.waiting.reading'), action: null, notes: [] };
  }
  if (findings.reading === 'partial') {
    return { title: label('ui.overview.findings.unread'), action: 'quality', notes };
  }
  if (!findings.audited) {
    return { title: label('ui.overview.findings.unaudited'), action: 'audit', notes };
  }
  return proposals.examples && !proposals.examples.pendingItems && proposals.contracts === 0 && proposals.evolutions === 0
    ? { title: label('ui.overview.waiting.nothing'), action: null, notes: [] }
    : { title: label('ui.overview.findings.none'), action: null, notes };
}

// « 7 examples to review · 15% of the proposed values set by AI ».
function examplesNote(label: Label, examples: OpenProposals | null): string {
  if (!examples) {
    return label('ui.overview.examples.unread');
  }
  if (!examples.pendingItems) {
    return label('ui.overview.examples.none');
  }
  const share = builtBy(examples);
  return [counted(label, 'ui.overview.examples', examples.pendingItems), ...(share ? [label('ui.overview.examples.ai', share.ai)] : [])].join(' · ');
}

// Their own zone, below, says when they could not be read.
function zoneNote(label: Label, key: string, count: number | null): string | null {
  return count ? counted(label, key, count) : null;
}

function counted(label: Label, key: string, count: number): string {
  return count === 1 ? label(`${key}.one`) : label(`${key}.many`, count);
}
