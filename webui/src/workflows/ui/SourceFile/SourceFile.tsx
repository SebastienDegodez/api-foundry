import { FilePicker } from '../../../shared/FilePicker/FilePicker';
import type { WorkflowsViewModel } from '../useWorkflowsViewModel';

export type SourceFileProps = {
  id: string;
  text: string;
  accept: string;
  multiple?: boolean;
  disabled: boolean;
  label: WorkflowsViewModel['label'];
  onChoose: (files: File[]) => void;
};

// One file of a way to build: its label, then the picker it names.
export const SourceFile = ({ id, text, accept, multiple, disabled, label, onChoose }: SourceFileProps) => (
  <>
    <label htmlFor={id}>{text}</label>
    {' '}<FilePicker id={id} accept={accept} multiple={multiple} disabled={disabled}
      chooseText={label('ui.sources.har.choose')} noneText={label('ui.sources.har.none')} onChoose={onChoose} />
  </>
);
