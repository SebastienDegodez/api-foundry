import { useState, type FormEvent } from 'react';
import type { PartnerCompanyImported } from '../../../shared/kernel/foundry';
import { refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { FocusNode } from '../../../shared/useFocus/useFocus';
import type { AdminGateway } from '../../application/AdminGateway';
import { partnerCompanyImportLines } from '../../application/admin';
import type { Asked } from '../usePartnerCompanyChange/usePartnerCompanyChange';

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
  // « Lumen Bank est importée », then what became of each API its file names.
  result: { title: string; lines: string[] } | null;
  fileNode: FocusNode;
  resultNode: FocusNode;
};

export type PartnerCompanyImportInput = {
  api: AdminGateway;
  labels: Labels;
  label: Label;
  decide: (asked: Asked<PartnerCompanyImported>) => void;
  nodeOf: (...keys: string[]) => FocusNode;
  focusOn: (...keys: string[]) => void;
};

// « Importer » (FR-601, FR-603): the file of an exported company, sent as it is; Foundry alone reads it. The result says what
// awaits an owner team and what was not taken; a refusal stays with the file, which can be changed.
export function usePartnerCompanyImport({ api, labels, label, decide, nodeOf, focusOn }: PartnerCompanyImportInput) {
  const [file, setFile] = useState<File | null>(null);
  const [importing, setImporting] = useState(false);
  const [pickerKey, setPickerKey] = useState(0);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  const [imported, setImported] = useState<PartnerCompanyImported['imported'] | null>(null);
  const submit = (event: FormEvent) => {
    event.preventDefault();
    if (!file || importing) {
      return;
    }
    setImporting(true);
    setRefusal(null);
    decide({
      ask: api.importPartnerCompany(file),
      done: answer => {
        setImporting(false);
        setFile(null);
        setPickerKey(key => key + 1);
        setImported(answer.imported);
        focusOn('imported');
      },
      refused: refused => {
        setImporting(false);
        setRefusal(refused);
        focusOn('import-file');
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
    result: imported && { title: label('ui.admin.partners.import.done', imported.name), lines: partnerCompanyImportLines(label, imported) },
    fileNode: nodeOf('import-file'),
    resultNode: nodeOf('imported')
  };
  return { viewModel, forget: () => setImported(null) };
}
