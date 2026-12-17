// The Settings screen (PRD §19), zones 3 to 6, as pure functions: what the person reads of the outputs, the language,
// the retention and the Microcks of the space, and which settings she changed. Every rule of a change (the languages,
// the bounds of the retention, the lines of config.yaml) is Foundry's: the screen only shows its answers. The resources
// it reads are the HTTP adapter's.
import type { MicrocksConnection, Repository, SettingsChange, SpaceSettings, StorageConnection } from '../../shared/kernel/foundry';

export const LANGUAGES = ['fr', 'en'];

// Zone 2: the follow-up modes a team chooses from (E2.6, E2.13).
export const MODES = ['alert-pr-on-demand', 'alert-and-pr', 'pr-only'];

// The settings the person changed, as Foundry takes them: each left out when it is the one read, so that its line of
// config.yaml stays as it is. A language left blank (the one on disk is not a language of Foundry and the person chose
// none) is not sent either.
export function changedSettings(read: Pick<SpaceSettings, 'language' | 'retentionDays'>, language: string, retention: string | number): SettingsChange {
  const changed: SettingsChange = {};
  if (language && language !== read.language) {
    changed.language = language;
  }
  if (String(retention).trim() !== read.retentionDays) {
    changed.retentionDays = String(retention).trim();
  }
  return changed;
}

// Zone 3, « Outputs » (E1.5): a pull request on each forge the space has an allowed repository on, the ZIP always
// offered, and the repository a pull request opens into first.
export function outputs(repositories: Repository[] | undefined) {
  const allowed = repositories ?? [];
  return {
    github: allowed.some(repository => repository.forge === 'github'),
    azureDevOps: allowed.some(repository => repository.forge === 'azure-devops'),
    zip: true,
    target: allowed.length ? allowed[0]!.name : ''
  };
}

// Zone 6, « Microcks »: what its status chip says; « checking » while Foundry has not answered, « unknown » when the
// question itself failed or Foundry cannot ask the address it is configured with.
export function microcksStatus(connection: Pick<MicrocksConnection, 'configured' | 'reachable'> | null | undefined): string {
  if (connection === undefined) {
    return 'checking';
  }
  if (connection === null) {
    return 'unknown';
  }
  if (!connection.configured) {
    return 'none';
  }
  if (connection.reachable === null || connection.reachable === undefined) {
    return 'unknown';
  }
  return connection.reachable ? 'reachable' : 'unreachable';
}

// The database card (#618 AC-04): what its status chip says; « none » when the instance keeps its state in files,
// « checking » while Foundry has not answered, « unknown » when the question failed or Foundry cannot say.
export type DatabaseStatus = 'checking' | 'unknown' | 'none' | 'reachable' | 'unavailable';

export function databaseStatus(connection: StorageConnection | null | undefined): DatabaseStatus {
  if (connection === undefined) {
    return 'checking';
  }
  if (connection === null) {
    return 'unknown';
  }
  if (connection.mode === 'file') {
    return 'none';
  }
  if (connection.reachable === null || connection.reachable === undefined) {
    return 'unknown';
  }
  return connection.reachable ? 'reachable' : 'unavailable';
}

// Where a refusal of « Save » is shown: under the field that caused it.
export function refusedField(reason: string | undefined, changed: SettingsChange): 'language' | 'retention' {
  if (reason === 'PrLanguageNotSupported') {
    return 'language';
  }
  if (reason === 'RetentionDaysInvalid') {
    return 'retention';
  }
  return 'retentionDays' in changed ? 'retention' : 'language';
}
