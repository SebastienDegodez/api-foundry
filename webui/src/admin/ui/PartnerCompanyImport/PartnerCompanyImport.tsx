// « Importer une entreprise exportée » (FR-601, FR-603): the file, what was refused of it, then what became of each API it names.
// Every expression is a field of the ViewModel.
import { FilePicker } from '../../../shared/FilePicker/FilePicker';
import type { PartnerCompanyImportViewModel } from '../usePartnerCompanyImport/usePartnerCompanyImport';
import './PartnerCompanyImport.css';

export type PartnerCompanyImportProps = { importing: PartnerCompanyImportViewModel };

export const PartnerCompanyImport = ({ importing: vm }: PartnerCompanyImportProps) => (
  <div className="partner-company-import">
    <form aria-labelledby="partner-import-title" onSubmit={vm.submit}>
      <h4 id="partner-import-title">{vm.label('ui.admin.partners.import.title')}</h4>
      <p id="partner-import-hint" className="hint">{vm.label('ui.admin.partners.import.hint')}</p>
      <p className="file">
        <label htmlFor="partner-import-file">{vm.label('ui.admin.partners.import.file')}</label>
        <FilePicker key={vm.pickerKey} id="partner-import-file" accept=".json,application/json" chooseText={vm.label('ui.admin.partners.import.choose')}
          noneText={vm.label('ui.admin.partners.import.noFile')} describedBy={vm.refusal ? 'partner-import-refusal partner-import-hint' : 'partner-import-hint'}
          invalid={vm.refusal !== null} node={vm.fileNode} onChoose={vm.choose} />
        <button type="submit" className="primary small" disabled={!vm.importable}>{vm.label('ui.admin.partners.import.submit')}</button>
      </p>
      {vm.refusal ? <p id="partner-import-refusal" className="refusal" role="alert">{vm.refusal}</p> : null}
    </form>
    {vm.result ? (
      <section className="imported" aria-labelledby="partner-imported-title">
        <h5 id="partner-imported-title" tabIndex={-1} ref={vm.resultNode}>{vm.result.title}</h5>
        <ul>{vm.result.lines.map(line => <li key={line}>{line}</li>)}</ul>
      </section>
    ) : null}
  </div>
);
