import type { TrustedPipelines } from '../../shared/kernel/foundry';

// What the trusted pipelines of an API ask of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface PipelinesGateway {
  // The pipelines trusted with the contract of this API (EP-007), and the decisions about them: « readable » is false for who may not read them.
  apiPipelines(name: string): Promise<TrustedPipelines>;
  // That of a repository of GitHub, « owner/name », authorised or revoked: each answers those of the API as they now are.
  authorisePipeline(name: string, repository: string): Promise<TrustedPipelines>;
  revokePipeline(name: string, repository: string): Promise<TrustedPipelines>;
}
