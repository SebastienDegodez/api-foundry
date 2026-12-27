import type { Contribution } from '../../shared/kernel/foundry';

// What the panel « Avec Foundry et Microcks » asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface ContributionGateway {
  // What Foundry and Microcks add to an API; none when there is nothing to read.
  contribution(name: string): Promise<Contribution | null>;
}
