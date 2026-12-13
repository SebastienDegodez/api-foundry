// The verb of an operation in a chip of its colour (« POST », « GET »…), as the menu and the title of the page of an
// operation draw it; nothing for an operation without verb.
export type VerbChipProps = { verb: string | null };

export const VerbChip = ({ verb }: VerbChipProps) => (verb ? <span className={`verb ${verb.toLowerCase()}`}>{verb}</span> : null);
