// The page of the proposed contract of an API without contract (EP-001-S15, FR-107, NFR-02) as pure functions: what a
// person of any team reads of it, proposed and not verified. Foundry decides what it holds (its version, its team, the
// dated review and its shape) and sends no value of the traffic, no reason of a decision and no reviewer: the page only
// writes its answer.
import type { ProposedApiContract, ProposedContractOperation } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { dayAndTime, versionText } from '../../shared/kernel/written';

export type ProposedContractFacts = {
  version: string;
  owner: string;
  // « en revue depuis le 2026-12-04 », « accepté le … », « rejeté le … », by the day of the person.
  review: string;
  rejected: boolean;
};

// Its version, its team and the dated review of the contract; none for a name the catalogue does not hold without
// contract.
export function contractFacts(label: Label, contract: ProposedApiContract): ProposedContractFacts | null {
  const { version, owner, proposedContract } = contract;
  if (!version || !owner || !proposedContract) {
    return null;
  }
  return {
    version: versionText(version),
    owner: owner.teams.join(', '),
    review: label(`ui.catalogue.proposal.${proposedContract.state}`, dayAndTime(proposedContract.at)?.[0] ?? ''),
    rejected: proposedContract.state === 'rejected'
  };
}

export type ProposedFieldRow = { key: string; path: string; place: string; required: string; types: string };
export type ProposedOperationBlock = { key: string; operation: string; fields: ProposedFieldRow[] };

// Its shape: one block per operation, « POST /points », in Foundry's order, then each field, where it stands, whether it is
// required and its types; never a value.
export function operationBlocks(label: Label, operations: ProposedContractOperation[]): ProposedOperationBlock[] {
  return operations.map(operation => ({
    key: `${operation.method} ${operation.path}`,
    operation: `${operation.method} ${operation.path}`,
    fields: operation.fields.map(field => ({
      key: `${field.place} ${field.path}`,
      path: field.path,
      place: field.place,
      required: label(field.required ? 'ui.proposedContract.required.yes' : 'ui.proposedContract.required.no'),
      types: field.types.join(', ')
    }))
  }));
}
