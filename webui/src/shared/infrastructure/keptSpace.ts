// The team space a person chose to work in, kept in their browser: the next visit opens on it. The storage may be missing
// or refuse access (private mode): the choice then lasts until the page closes.
const KEY = 'foundry.team-space';

export function keptSpace(storage: () => Pick<Storage, 'getItem'> = () => window.localStorage): string | null {
  try {
    return storage().getItem(KEY);
  } catch {
    return null;
  }
}

export function keepSpace(space: string, storage: () => Pick<Storage, 'setItem'> = () => window.localStorage): void {
  try {
    storage().setItem(KEY, space);
  } catch {
    // kept for this page only
  }
}
