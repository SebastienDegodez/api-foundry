import type { OpenedPullRequest } from '../../shared/kernel/foundry';

// What the correction preview asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface CorrectionGateway {
  openContractCorrection(key: string, digest: string): Promise<OpenedPullRequest>;
}
