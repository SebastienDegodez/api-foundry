// How the pages write a command to copy, the same for every command of the portal.

// A quote inside single quotes: close them, write the quote, open them again.
const ESCAPED_QUOTE = String.raw`'\''`;

// A word of a command as a shell reads it: as it is, or between single quotes; zsh expands a word that starts with « = ».
export function shellWord(word: string): string {
  return /^[\w@%+:,./-][\w@%+=:,./-]*$/.test(word) ? word : `'${word.replaceAll("'", ESCAPED_QUOTE)}'`;
}
