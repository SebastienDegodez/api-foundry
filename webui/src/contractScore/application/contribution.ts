// What Foundry and Microcks add to an API, as a use case: Foundry counts it; the page only lays out what it answers.
import type { Contribution } from '../../shared/kernel/foundry';
import type { ContributionGateway } from './ContributionGateway';

export function readContribution(gateway: ContributionGateway, name: string): Promise<Contribution | null> {
  return gateway.contribution(name);
}
