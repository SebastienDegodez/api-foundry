import type { GenerateViewModel } from '../useGenerateViewModel';

export type KindChoiceProps = Pick<GenerateViewModel, 'label'> & {
  value: string;
  title: string;
  selected: boolean;
  onChoose: (kind: string) => void;
};

// One kind of result (zone 1): a card holding a radio named by its title, what it reads and what it gives.
export const KindChoice = ({ label, value, title, selected, onChoose }: KindChoiceProps) => (
  <div className={`kind${selected ? ' selected' : ''}`} onClick={() => onChoose(value)}>
    <span className="kind-name">
      <input type="radio" name="kind" value={value} checked={selected}
        aria-labelledby={`kind-${value}`} onChange={() => onChoose(value)} />
      <span id={`kind-${value}`}>{label(title)}</span>
    </span>
    {' '}<span className="line"><strong>{label('ui.generate.from')}</strong> {label(`${title}.from`)}</span>
    {' '}<span className="line"><strong>{label('ui.generate.gives')}</strong> {label(`${title}.gives`)}</span>
    {' '}<span className="chip">{label('ui.generate.noAi')}</span>
  </div>
);
