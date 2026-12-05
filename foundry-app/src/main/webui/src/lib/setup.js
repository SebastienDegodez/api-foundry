// The first launch of a stand-alone team space (PRD E5.6, §19 Premier
// lancement): what the page sends and shows. Foundry decides; these helpers
// only shape the request and the text.

export const CONTRACT_FILES = '**/openapi.{yaml,json}';
export const FORGES = ['github', 'azure-devops'];
export const CAPABILITIES = ['sources', 'mapping', 'delivery', 'divergences', 'mocks', 'workflows'];

// The query that counts the contract files of a repository on its forge
// (GitHub unless told otherwise), or null while one of the two fields is empty.
export function contractsQuery(repository, files, forge = 'github') {
  const named = repository.trim();
  const pattern = files.trim();
  if (!named || !pattern) {
    return null;
  }
  return `/api/team-space/setup/contracts?forge=${encodeURIComponent(forge)}&repository=${encodeURIComponent(named)}&files=${encodeURIComponent(pattern)}`;
}

// The choices « Finish setup » records: Microcks only when it was connected,
// skipped otherwise (not decided counts as skipped).
export function setupChoices({ forge = 'github', repository, contractFiles, delivery, microcks, microcksUrl,
  serviceAccount }) {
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
export function collectorConfig(location, tokenNote) {
  return `endpoint: ${location.protocol}//${location.hostname}:4318\nheaders:\n  x-foundry-token: <${tokenNote}>`;
}

// The banner « Working without Microcks » shows once a first launch skipped
// Microcks, never during the first launch itself.
export function showsWithoutMicrocks(setup, screen) {
  return Boolean(setup?.withoutMicrocks) && screen !== 'onboarding';
}
