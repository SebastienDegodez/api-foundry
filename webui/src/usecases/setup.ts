// The first launch of a stand-alone team space (PRD E5.6, §19 Premier
// lancement): what the page sends and shows. Foundry decides; these helpers
// only shape the request and the text.
import type { RepositoryContractsQuery, SetupChoices, TeamSetup } from '../ports/FoundryApi';

export const CONTRACT_FILES = '**/openapi.{yaml,json}';
export const FORGES = ['github', 'azure-devops'] as const;
export const CAPABILITIES = ['sources', 'mapping', 'delivery', 'divergences', 'mocks', 'workflows'] as const;

// Where the person stands with Microcks: not decided yet, connected, or skipped.
export type MicrocksDecision = 'undecided' | 'connected' | 'skipped';

// What the person filled in, as typed.
export type SetupForm = {
  forge?: string;
  repository: string;
  contractFiles: string;
  delivery: string;
  microcks?: MicrocksDecision;
  microcksUrl: string;
  serviceAccount: string;
};

// The question that counts the contract files of a repository on its forge
// (GitHub unless told otherwise), or null while one of the two fields is empty.
export function contractsQuery(repository: string, files: string, forge = 'github'): RepositoryContractsQuery | null {
  const named = repository.trim();
  const pattern = files.trim();
  if (!named || !pattern) {
    return null;
  }
  return { forge, repository: named, files: pattern };
}

// The choices « Finish setup » records: Microcks only when it was connected,
// skipped otherwise (not decided counts as skipped).
export function setupChoices({ forge = 'github', repository, contractFiles, delivery, microcks, microcksUrl,
  serviceAccount }: SetupForm): SetupChoices {
  return {
    forge,
    repository: repository.trim(),
    contractFiles: contractFiles.trim(),
    delivery,
    microcks: microcks === 'connected' ? { url: microcksUrl.trim(), serviceAccount: serviceAccount.trim() } : null
  };
}

// The Collector configuration of step « Traffic »: Foundry's OTLP/HTTP port on
// the host the page was served from.
export function collectorConfig(location: Pick<Location, 'protocol' | 'hostname'>, tokenNote: string) {
  return `endpoint: ${location.protocol}//${location.hostname}:4318\nheaders:\n  x-foundry-token: <${tokenNote}>`;
}

// The banner « Working without Microcks » shows once a first launch skipped
// Microcks, never during the first launch itself.
export function showsWithoutMicrocks(setup: Pick<TeamSetup, 'withoutMicrocks'> | null | undefined, screen: string) {
  return Boolean(setup?.withoutMicrocks) && screen !== 'onboarding';
}
