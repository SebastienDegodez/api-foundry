import './ChoiceChips.css';

export type ChoiceChipsProps = { group: string; legend: string; choices: { key: string; name: string }[]; chosen: string | undefined; choose: (key: string) => void };

// One choice among several, each by its name in a chip: a message to read, an example, a type. Its group keeps apart two choices of a page.
export const ChoiceChips = ({ group, legend, choices, chosen, choose }: ChoiceChipsProps) => (
  <fieldset className="choice">
    <legend>{legend}</legend>
    {choices.map(one => (
      <label key={one.key}>
        <input type="radio" name={group} checked={one.key === chosen} onChange={() => choose(one.key)} />
        <span>{one.name}</span>
      </label>
    ))}
  </fieldset>
);
