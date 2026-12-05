// The Settings screen (PRD §19), zones 3 to 6, as pure functions: what the
// person reads of the outputs, the language, the retention and the Microcks of
// the space, and which settings she changed. Every rule of a change (the
// languages, the bounds of the retention, the lines of config.yaml) is
// Foundry's: the screen only shows its answers.

export const SPACE_SETTINGS = '/api/team-folder/settings';
export const TEAM_FOLDER = '/api/team-folder';
export const MICROCKS_CONNECTION = '/api/microcks/connection';
export const LANGUAGES = ['fr', 'en'];

// The settings the person changed, as Foundry takes them: each left out when it
// is the one read, so that its line of config.yaml stays as it is.
export function changedSettings(read, language, retention) {
  const changed = {};
  if (language !== read.language) {
    changed.language = language;
  }
  if (String(retention).trim() !== read.retentionDays) {
    changed.retentionDays = String(retention).trim();
  }
  return changed;
}

// Zone 3, « Outputs » (E1.5): a pull request on each forge the space has an
// allowed repository on, the ZIP always offered, and the repository a pull
// request opens into first.
export function outputs(repositories) {
  const allowed = repositories ?? [];
  return {
    github: allowed.some(repository => repository.forge === 'github'),
    azureDevOps: allowed.some(repository => repository.forge === 'azure-devops'),
    zip: true,
    target: allowed.length ? allowed[0].name : ''
  };
}

// Zone 6, « Microcks »: what its status chip says; « checking » while Foundry
// has not answered, « unknown » when the question itself failed.
export function microcksStatus(connection) {
  if (connection === undefined) {
    return 'checking';
  }
  if (connection === null) {
    return 'unknown';
  }
  if (!connection.configured) {
    return 'none';
  }
  return connection.reachable ? 'reachable' : 'unreachable';
}
