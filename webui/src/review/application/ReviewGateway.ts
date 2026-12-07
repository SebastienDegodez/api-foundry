import type { AutomaticMerge, Cancellation, Conformance, Decisions, ItemKey, ReviewedProposal } from '../../shared/kernel/foundry';

// What the Review screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface ReviewGateway {
  // The journal of the team space, or of one proposal.
  decisions(proposalId?: string): Promise<Decisions>;
  proposal(proposalId: string): Promise<ReviewedProposal>;
  automaticMerge(proposalId: string): Promise<AutomaticMerge>;
  acceptItem(proposalId: string, item: ItemKey): Promise<ReviewedProposal>;
  rejectItem(proposalId: string, item: ItemKey, reason: string): Promise<ReviewedProposal>;
  correctItem(proposalId: string, item: ItemKey, path: string, value: string): Promise<ReviewedProposal>;
  // What the contract says of the value typed in the editor of an example; changes nothing.
  validateValue(proposalId: string, item: ItemKey, path: string, value: string): Promise<Conformance>;
  cancelAcceptance(proposalId: string, item: ItemKey): Promise<Cancellation>;
  approve(proposalId: string): Promise<ReviewedProposal>;
  // Where the examples archive of an approved proposal is downloaded.
  archiveUrl(proposalId: string): string;
}
