import { useId } from 'react';

type Chip = { value: string; label: string; chosen: boolean };

export type FilterChipsProps<C extends Chip> = { name: string; chips: C[]; onChoose: (value: C['value']) => void };

// One filter of the catalogue under its name: a chip per value, pressed while chosen.
export const FilterChips = <C extends Chip>({ name, chips, onChoose }: FilterChipsProps<C>) => {
  const title = useId();
  return (
    <div className="chips" role="group" aria-labelledby={title}>
      <span id={title} className="name">{name}</span>
      {chips.map(chip => (
        <button key={chip.value} type="button" className="chip" aria-pressed={chip.chosen} onClick={() => onChoose(chip.value)}>{chip.label}</button>
      ))}
    </div>
  );
};
