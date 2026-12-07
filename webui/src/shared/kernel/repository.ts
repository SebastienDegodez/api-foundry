import type { Repository } from './foundry';

// A repository the team space allows as the value of an option, and back.
export function repositoryOption(repository: Repository): string {
  return `${repository.forge}:${repository.name}`;
}

export function chosenRepository(option: string): Repository {
  const separator = option.indexOf(':');
  return { forge: option.slice(0, separator), name: option.slice(separator + 1) };
}
