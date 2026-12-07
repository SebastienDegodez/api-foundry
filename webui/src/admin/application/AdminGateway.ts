import type { AiProviders, AiUsage } from '../../shared/kernel/foundry';

// What the Administration screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface AdminGateway {
  // Only an administrator reads them.
  aiProviders(): Promise<AiProviders>;
  aiUsage(): Promise<AiUsage>;
}
