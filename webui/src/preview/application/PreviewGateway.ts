import type { DeliveryPreview, OpenedPullRequest, PullRequestDescription, PullRequestTarget, PullRequestText, ReviewedProposal } from '../../shared/kernel/foundry';

// What the delivery preview asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface PreviewGateway {
  proposal(proposalId: string): Promise<ReviewedProposal>;
  approve(proposalId: string): Promise<ReviewedProposal>;
  // Where the examples archive of an approved proposal is downloaded.
  archiveUrl(proposalId: string): string;
  deliveryPreview(proposalId: string): Promise<DeliveryPreview>;
  pullRequestDescription(proposalId: string): Promise<PullRequestDescription>;
  // Rewrites the title and body of the pull request; answers the description as it now reads.
  editPullRequestDescription(proposalId: string, text: PullRequestText): Promise<PullRequestDescription>;
  // Approves the proposal when nobody did, then opens the pull request with the reviewed text.
  openPullRequest(proposalId: string, target: PullRequestTarget): Promise<OpenedPullRequest>;
}
