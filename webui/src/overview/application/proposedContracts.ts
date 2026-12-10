// The proposed contracts zone of the Overview (FR-107): the contracts Foundry deduced from the traffic of flows without a
// contract, as GET /api/proposed-contracts lists them, then the decision of a person on each. Structure only, never a
// value of the traffic (NFR-02).
import type { Label } from '../../shared/kernel/labels';
import type { ProposedContract, ProposedContractEntry, ProposedField } from '../../shared/kernel/foundry';

// The day and the hour of an instant, as the zone writes them: YYYY-MM-DD and HH:mm in UTC; none when unreadable.
export function dayAndHour(instant: string | null): [string, string] {
  const time = new Date(instant ?? '');
  if (Number.isNaN(time.getTime())) {
    return ['', ''];
  }
  const written = time.toISOString();
  return [written.slice(0, 10), written.slice(11, 16)];
}

// Only a pending contract is decided: a decision is final.
export const decidable = (entry: Pick<ProposedContractEntry, 'state'>) => entry.state === 'pending';

// « proposed on 2026-12-09 at 10:00 ».
export function proposedOn(label: Label, entry: Pick<ProposedContractEntry, 'proposedAt'>): string {
  return label('ui.overview.proposedContracts.proposedOn', ...dayAndHour(entry.proposedAt));
}

// « 3 operations », singular or plural.
export function operationCount(label: Label, count: number): string {
  return label(count === 1 ? 'ui.overview.proposedContracts.operations.one' : 'ui.overview.proposedContracts.operations.many', count);
}

// « pending review », « accepted by Inès on 2026-12-11 at 14:20 », « rejected by Inès on 2026-12-11 at 14:25 ».
export function stateText(label: Label, entry: Pick<ProposedContractEntry, 'state' | 'decidedBy' | 'decidedAt'>): string {
  if (entry.state === 'pending') {
    return label('ui.overview.proposedContracts.pending');
  }
  const key = entry.state === 'accepted' ? 'ui.overview.proposedContracts.acceptedBy' : 'ui.overview.proposedContracts.rejectedBy';
  return label(key, entry.decidedBy ?? '', ...dayAndHour(entry.decidedAt));
}

// A field as the person reads it: « body amount · required · integer ».
export function fieldText(label: Label, field: ProposedField): string {
  const presence = label(field.required ? 'ui.overview.proposedContracts.required' : 'ui.overview.proposedContracts.optional');
  return [`${field.place} ${field.path}`, presence, field.types.join(' | ')].filter(part => part.trim() !== '').join(' · ');
}

// The list entry of a contract a command answered, to replace its row before the list is read again.
export function entryOf(contract: ProposedContract): ProposedContractEntry {
  const { id, flow, proposedAt, state, decidedBy, decidedAt } = contract;
  return { id, flow, proposedAt, operations: contract.operations.length, state, decidedBy, decidedAt };
}

// The refresh rule: the row of the contract a decision answered takes its new state, the others stay as they are.
export function withDecided(entries: ProposedContractEntry[], decided: ProposedContract): ProposedContractEntry[] {
  return entries.map(entry => (entry.id === decided.id ? entryOf(decided) : entry));
}
