import { useState } from 'react';
import type { BuiltFile } from '../../../shared/kernel/foundry';
import type { Label, Refusal } from '../../../shared/kernel/labels';
import type { AdminGateway } from '../../application/AdminGateway';
import { partnerCompanyExported } from '../../application/admin';

export type SaveFile = (text: string, name: string, type: string) => void;

export type PartnerCompanyExportInput = {
  api: AdminGateway;
  label: Label;
  saveFile: SaveFile;
  // Asks Foundry, unless the screen was left meanwhile.
  whileHere: (asked: { ask: Promise<BuiltFile>; done: (file: BuiltFile) => void; refused: (refusal: Refusal) => void }) => void;
  onRefused: (refusal: Refusal) => void;
};

// « Exporter » (FR-601, FR-603): the file of a declared company, saved under the name Foundry gives it, then said, with what it
// holds and how many APIs it only counts: the page keeps none of it.
export function usePartnerCompanyExport({ api, label, saveFile, whileHere, onRefused }: PartnerCompanyExportInput) {
  const [exported, setExported] = useState('');
  const start = (company: string, name: string) => whileHere({
    ask: api.exportPartnerCompany(company),
    done: file => {
      saveFile(file.text, file.name, 'application/json');
      setExported(partnerCompanyExported(label, name, file));
    },
    refused: onRefused
  });
  return { start, exported, forget: () => setExported('') };
}
