import { useState, type FormEvent } from 'react';
import type { PartnerCompanyImported } from '../../../shared/kernel/foundry';
import { refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { FocusNode } from '../../../shared/useFocus/useFocus';
import type { AdminGateway } from '../../application/AdminGateway';
import { partnerCompanyImportResult, type PartnerCompanyImportResult } from '../../application/admin';

export type PartnerCompanyImportViewModel = {
  label: Label;
  choose: (files: File[]) => void;
  // Another one each time a file is imported: the picker forgets it.
  pickerKey: number;
  // Whether a file is chosen and no import is on its way.
  importable: boolean;
  submit: (event: FormEvent) => void;
  // What was refused of the file chosen, until another one is.
  refusal: string | null;
  result: PartnerCompanyImportResult | null;
  fileNode: FocusNode;
  resultNode: FocusNode;
};

export type PartnerCompanyImportInput = {
  api: AdminGateway;
  labels: Labels;
  label: Label;
  // Asks Foundry, unless the screen was left meanwhile.
  whileHere: (asked: { ask: Promise<PartnerCompanyImported>; done: (imported: PartnerCompanyImported) => void; refused: (refusal: Refusal) => void }) => void;
  // Reads the companies again: an import refused may have been made all the same, its answer lost on the way.
  refresh: () => void;
  nodeOf: (...keys: string[]) => FocusNode;
  focusOn: (...keys: string[]) => void;
};

// « Importer » (FR-601, FR-603): the file of an exported company, sent as it is; Foundry alone reads it. The result says what
// awaits an owner team and what was not taken; a refusal stays with the file, which can be changed.
export function usePartnerCompanyImport({ api, labels, label, whileHere, refresh, nodeOf, focusOn }: PartnerCompanyImportInput) {
  const [file, setFile] = useState<File | null>(null);
  const [importing, setImporting] = useState(false);
  const [pickerKey, setPickerKey] = useState(0);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  const [imported, setImported] = useState<PartnerCompanyImported | null>(null);
  const submit = (event: FormEvent) => {
    event.preventDefault();
    if (!file || importing) {
      return;
    }
    setImporting(true);
    setRefusal(null);
    whileHere({
      ask: api.importPartnerCompany(file),
      done: answer => {
        setImporting(false);
        setFile(null);
        setPickerKey(key => key + 1);
        setImported(answer);
        focusOn('imported');
        refresh();
      },
      refused: refused => {
        setImporting(false);
        setRefusal(refused);
        focusOn('import-file');
        refresh();
      }
    });
  };
  const viewModel: PartnerCompanyImportViewModel = {
    label,
    choose: files => {
      setFile(files[0] ?? null);
      setRefusal(null);
    },
    pickerKey,
    importable: file !== null && !importing,
    submit,
    refusal: refusal && refusalText(labels, refusal),
    result: imported && partnerCompanyImportResult(label, imported),
    fileNode: nodeOf('import-file'),
    resultNode: nodeOf('imported')
  };
  return { viewModel, forget: () => setImported(null) };
}
