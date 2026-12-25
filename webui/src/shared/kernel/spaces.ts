import type { SpaceName } from './foundry';
import type { Label } from './labels';

// A team space to choose or to read: its identifier, sent to Foundry, and how it is written.
export type SpaceChoice = { id: string; text: string };

// « Paiements Europe · paiements »: two spaces may have the same name, so the identifier always comes with it; alone for a
// space without a name (A2.2).
export const spaceText = (label: Label, id: string, name: string | null | undefined): string => (name ? label('ui.space.named', name, id) : id);

// The team spaces as they are written, in the order Foundry answers them; without names when an older Foundry answers, during an update.
export const spaceChoices = (label: Label, { spaces, names = [] }: { spaces: string[]; names?: SpaceName[] }): SpaceChoice[] =>
  spaces.map(id => ({ id, text: spaceText(label, id, names.find(({ space }) => space === id)?.name) }));
