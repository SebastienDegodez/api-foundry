// How the pages write a command to copy, the same for every command of the portal, and the commands several pages give.

// A quote inside single quotes: close them, write the quote, open them again.
const ESCAPED_QUOTE = String.raw`'\''`;

// A word of a command as a shell reads it: as it is, or between single quotes; zsh expands a word that starts with « = ».
export function shellWord(word: string): string {
  return /^[\w@%+:,./-][\w@%+=:,./-]*$/.test(word) ? word : `'${word.replaceAll("'", ESCAPED_QUOTE)}'`;
}

// The language Foundry generates a client in, the only one it migrates (FR-410).
export const DOTNET = 'csharp';

// The command that generates the client of the API in a language, as the person types it (FR-401).
export function generateCommand(api: string, language: string): string {
  return `foundry client generate ${shellWord(api)} --lang ${language}`;
}

// The command that lists the calls of the .NET code a new version of the API touches (FR-505).
export function migrateCommand(api: string, version: string): string {
  return `foundry migrate ${shellWord(api)} --to ${shellWord(version)}`;
}

// The same command, which also writes in the repository the fixes it shows.
export function applyCommand(api: string, version: string): string {
  return `${migrateCommand(api, version)} --apply`;
}
