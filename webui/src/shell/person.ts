// The person signed in on the standalone shell, as its avatar shows them (EP-001-S17): the initials of the name Foundry gives.

// The first letters of their first and last names, else the first two letters of their one name, in capitals.
export function initialsOf(name: string): string {
  const words = name.trim().split(/\s+/).map(word => Array.from(word));
  const first = words[0] ?? [];
  const last = words.length > 1 ? (words[words.length - 1] ?? []) : [];
  const letters = last.length > 0 ? [first[0], last[0]] : first.slice(0, 2);
  return letters.join('').toLocaleUpperCase();
}
