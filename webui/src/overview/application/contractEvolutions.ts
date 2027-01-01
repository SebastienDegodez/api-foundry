// The changes of contracts agents propose to the team that owns the API (FR-204), as GET /api/contract-evolutions lists them: who asks for what, why, and
// the exact lines; then what the team decided (#551), and what the team whose agents proposed them reads of it.
import { diffKind, diffLine } from '../../shared/kernel/diff';
import type { ContractEvolution, SentEvolution } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { linked } from './overview';
import { dayAndHour, proposedOn } from './proposedContracts';

export type EvolutionRow = {
  key: string;
  // « acme-payments 2.3.0 ».
  api: string;
  // « Karim, of checkout-team, with claude-code ».
  by: string;
  proposed: string;
  reason: string;
  // What unfolds the changes: « Read the 2 changes ».
  read: string;
  changes: { key: number; from: string; lines: { key: number; kind: string; text: string }[] }[];
  // Null while the team has to decide.
  decided: EvolutionDecided | null;
};

// « Accepted by Inès, of payments-team, on 2027-01-12 at 14:20 », its pull request, or the reason of the rejection.
export type EvolutionDecided = { text: string; rejection: string | null; pullRequest: string | null };

export type SentEvolutionRow = Pick<EvolutionRow, 'key' | 'api' | 'by' | 'proposed' | 'reason'> & { state: string; pullRequest: string | null };

// Another team writes these texts: a character that shows nothing, or that turns the direction of reading, shows as its code.
const visible = (text: string) => text.replace(/\p{Cf}/gu, hidden => `[U+${hidden.codePointAt(0)!.toString(16).toUpperCase().padStart(4, '0')}]`);

export const inReview = (evolution: Pick<ContractEvolution, 'state'>) => evolution.state === 'inReview';

// No link to a pull request outside https.
const pullRequestOf = ({ pullRequest }: Pick<ContractEvolution, 'pullRequest'>) => (linked(pullRequest) ? pullRequest : null);

export function decidedText(label: Label, evolution: ContractEvolution): EvolutionDecided {
  const key = evolution.state === 'rejected' ? 'ui.overview.contractEvolutions.rejectedBy' : 'ui.overview.contractEvolutions.acceptedBy';
  return {
    text: label(key, evolution.decidedBy, evolution.decidedByTeamSpace, ...dayAndHour(evolution.decidedAt)),
    rejection: evolution.rejectionReason === null ? null : label('ui.overview.contractEvolutions.rejection', evolution.rejectionReason),
    pullRequest: pullRequestOf(evolution)
  };
}

export function evolutionRows(label: Label, evolutions: ContractEvolution[]): EvolutionRow[] {
  return evolutions.map(evolution => ({
    key: evolution.id,
    api: `${evolution.api} ${evolution.version}`,
    by: label('ui.overview.contractEvolutions.by', evolution.person, evolution.teamSpace, evolution.agent),
    proposed: proposedOn(label, evolution),
    reason: visible(evolution.reason),
    read: evolution.changes.length === 1
      ? label('ui.overview.contractEvolutions.read.one')
      : label('ui.overview.contractEvolutions.read.many', evolution.changes.length),
    changes: evolution.changes.map((change, key) => ({
      key,
      from: label('ui.overview.contractEvolutions.fromLine', change.line),
      lines: change.lines.map((line, at) => ({ key: at, kind: diffKind(line), text: visible(diffLine(line)) }))
    })),
    decided: inReview(evolution) ? null : decidedText(label, evolution)
  }));
}

// The change a decision answered takes its new state before the list is read again.
export function withDecidedEvolution(evolutions: ContractEvolution[], decided: ContractEvolution): ContractEvolution[] {
  return evolutions.map(evolution => (evolution.id === decided.id ? decided : evolution));
}

// What the team whose agents proposed them reads: the state and the pull request, never why one was rejected.
export function sentEvolutionRows(label: Label, evolutions: SentEvolution[]): SentEvolutionRow[] {
  return evolutions.map(evolution => ({
    key: evolution.id,
    api: `${evolution.api} ${evolution.version}`,
    by: label('ui.overview.sentEvolutions.by', evolution.person, evolution.agent),
    proposed: proposedOn(label, evolution),
    reason: evolution.reason,
    state: label(`ui.overview.sentEvolutions.${evolution.state}`),
    pullRequest: pullRequestOf(evolution)
  }));
}
