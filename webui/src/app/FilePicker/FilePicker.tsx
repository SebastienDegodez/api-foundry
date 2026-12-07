import { useState } from 'react';

export type FilePickerProps = {
  id: string;
  accept: string;
  multiple?: boolean;
  disabled?: boolean;
  chooseText: string;
  noneText: string;
  nameId?: string;
  // When the page knows better what is chosen (it can forget a file), the text it shows; otherwise the picker keeps the names.
  shown?: string;
  onChoose: (files: File[]) => void;
};

// The one control to pick files, on every page: a secondary button, then the name of what was chosen (several names
// joined), ellipsed with the whole name in its title. The native input stays in the page, hidden, for assistive
// technology and for tests; its own label (the field's) names it. A parent that wants the control forgotten gives it a new key.
export const FilePicker = ({ id, accept, multiple, disabled, chooseText, noneText, nameId, shown, onChoose }: FilePickerProps) => {
  const [names, setNames] = useState('');
  return (
    <span className="file-picker">
      <label className="secondary file-picker-button" aria-disabled={disabled || undefined}>
        {chooseText}
        <input id={id} type="file" accept={accept} multiple={multiple} disabled={disabled}
          onChange={event => {
            const files = [...(event.currentTarget.files ?? [])];
            setNames(files.map(file => file.name).join(', '));
            onChoose(files);
          }} />
      </label>
      <span id={nameId} className="file-picker-name" title={shown || names || undefined}>{shown || names || noneText}</span>
    </span>
  );
};
