// Ported from foundry-app/src/main/webui/src/lib/context.js (what the Preview screen uses of it): a repository the team
// space allows as the value of an option, and back. The name of the forge on the button is overview.ts's forgeName.
import type { Repository } from '../ports/FoundryApi';

export function repositoryOption(repository: Repository): string {
  return `${repository.forge}:${repository.name}`;
}

export function chosenRepository(option: string): Repository {
  const separator = option.indexOf(':');
  return { forge: option.slice(0, separator), name: option.slice(separator + 1) };
}
