// How the pages write a command to copy, the same for every command of the portal.

// A word of a command as a shell reads it: as it is, or between single quotes; zsh expands a word that starts with « = ».
export function shellWord(word: string): string {
  return /^[\w@%+:,./-][\w@%+=:,./-]*$/.test(word) ? word : `'${word.replaceAll("'", `'\\''`)}'`;
}
