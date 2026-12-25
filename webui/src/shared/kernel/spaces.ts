import type { SpaceName } from './foundry';

// A team space to choose or to read: its identifier, sent to Foundry, and how it is written.
export type SpaceChoice = { id: string; text: string };

// « Paiements Europe · paiements »: two spaces may have the same name, so the identifier always comes with it; alone for a
// space without a name (A2.2). Written alike in every language, so it is no label: the name is read before the labels arrive, too.
export const spaceText = (id: string, name: string | null | undefined): string => (name ? `${name} · ${id}` : id);

// The team spaces as they are written, in the order Foundry answers them; without names when an older Foundry answers, during an update.
export const spaceChoices = ({ spaces, names = [] }: { spaces: string[]; names?: SpaceName[] }): SpaceChoice[] =>
  spaces.map(id => ({ id, text: spaceText(id, names.find(({ space }) => space === id)?.name) }));
