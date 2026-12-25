import type { Label } from '../../shared/kernel/labels';
import type { SpaceChoice } from '../../shared/kernel/spaces';
import './SpacePicker.css';

export type SpacePickerProps = {
  label: Label;
  spaces: SpaceChoice[];
  chosen: string | undefined;
  onSpace: (space: string) => void;
};

// The team space the person works in, among those where they have a role.
export const SpacePicker = ({ label, spaces, chosen, onSpace }: SpacePickerProps) => (
  <label className="space-picker">
    <span className="space-label">{label('ui.overview.space')}</span>
    <select className="foundry-select" value={chosen} onChange={event => onSpace(event.target.value)}>
      {spaces.map(({ id, text }) => <option key={id} value={id}>{text}</option>)}
    </select>
  </label>
);
