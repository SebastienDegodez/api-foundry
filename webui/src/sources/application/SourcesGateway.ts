import type { ContractSources, HarReport, PathPatterns, ReviewedProposal, TeamFolder, TrafficBindings, TrafficCandidates, TrafficListener } from '../../shared/kernel/foundry';

// What the Sources screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface SourcesGateway {
  trafficBindings(): Promise<TrafficBindings>;
  contractSources(): Promise<ContractSources>;
  trafficListener(): Promise<TrafficListener>;
  trafficCandidates(): Promise<TrafficCandidates>;
  // Opens the candidate examples of an API as a proposal to review.
  openTrafficCandidates(apiName: string, apiVersion: string): Promise<ReviewedProposal>;
  // Posts a HAR file as it is, its bytes unread by the page (E2.17).
  importHar(file: Blob): Promise<HarReport>;
  pathPatterns(): Promise<PathPatterns>;
  // A person confirms or corrects a pattern as listed; both answer the patterns as they now read.
  confirmPathPattern(pattern: string): Promise<PathPatterns>;
  correctPathPattern(pattern: string, corrected: string): Promise<PathPatterns>;
  teamFolder(): Promise<TeamFolder>;
}
