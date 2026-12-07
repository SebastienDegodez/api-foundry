import type { RepositoryContracts, RepositoryContractsQuery, SetupChoices, TeamSetup } from '../../shared/kernel/foundry';

// What the first launch asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface OnboardingGateway {
  // Counts the contract files the first launch would read; changes nothing.
  repositoryContracts(query: RepositoryContractsQuery): Promise<RepositoryContracts>;
  // Records the choices of the first launch under the caller's name; answers the setup as it now reads.
  setUpTeamSpace(choices: SetupChoices): Promise<TeamSetup>;
}
