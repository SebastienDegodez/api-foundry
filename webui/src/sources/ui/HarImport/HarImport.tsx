import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import { FilePicker } from '../../../shared/FilePicker/FilePicker';
import type { SourcesViewModel } from '../useSourcesViewModel';

export type HarImportProps = { label: SourcesViewModel['label']; har: SourcesViewModel['har'] };

// The import of a HAR file a browser recorded, masked before it is kept.
export const HarImport = ({ label, har }: HarImportProps) => (
  <>
    <h4>{label('ui.sources.har')}</h4>
    <form id="har-import" className="har" onSubmit={har.submit}>
      <p className="har-intro">{label('ui.sources.har.intro')}</p>
      <p id="har-masking" className="masking" role="note">{label('ui.sources.har.masking')}</p>
      <span className="har-file">{label('ui.sources.har.file')}</span>
      {' '}<FilePicker id="har-file" accept=".har,.json,.gz,application/json" nameId="har-name" shown={har.fileName}
        chooseText={label('ui.sources.har.choose')} noneText={label('ui.sources.har.none')}
        onChoose={files => har.choose(files[0] ?? null)} />
      {' '}<ChangeButton type="submit" className="primary" disabled={har.submitDisabled}>{har.submitText}</ChangeButton>
      {har.report ? <p id="har-report" className="report" role="status">{har.report}</p> : null}
    </form>
  </>
);
