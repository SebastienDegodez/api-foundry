// The ViewModel of the partner companies in the Administration (FR-603): each company the platform welcomes, with the issuer
// that federates its people, its administrator and who declared it and changed it when, the form that declares one, the one that
// changes one, the window that withdraws one, and the journal of what was decided. Offered to an
// administrator only: a person Foundry refuses to read them sees nothing of the zone, the shell already showing the refusal
// for the providers. Foundry decides what it admits; a refusal is written under the form, whose fields stay filled.
import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import type { ConfirmationViewModel } from '../../../shared/ConfirmationWindow/ConfirmationWindow';
import type { PartnerCompanies, PartnerCompany } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import type { AdminGateway } from '../../application/AdminGateway';
import { partnerCompanyJournal, partnerCompanyRows, type PartnerCompanyJournalLine, type PartnerCompanyRow } from '../../application/admin';
import { usePartnerCompanyChange, type Asked, type PartnerCompanyChangeViewModel } from '../usePartnerCompanyChange/usePartnerCompanyChange';
import { usePartnerCompanyExport, type SaveFile } from '../usePartnerCompanyExport/usePartnerCompanyExport';
import { usePartnerCompanyImport, type PartnerCompanyImportViewModel } from '../usePartnerCompanyImport/usePartnerCompanyImport';
import { usePartnerCompanyWithdrawal } from '../usePartnerCompanyWithdrawal/usePartnerCompanyWithdrawal';

export type PartnerCompaniesViewModelInput = { api: AdminGateway; labels: Labels; saveFile: SaveFile };

export type PartnerCompanyField = { key: 'name' | 'issuer' | 'administrator'; label: string; type: 'text' | 'url' | 'email'; example: string; value: string; write: (value: string) => void };

export type PartnerCompaniesViewModel = {
  label: Label;
  rows: PartnerCompanyRow[];
  journal: PartnerCompanyJournalLine[];
  // « Modifier » and « Retirer » of a row: the companies are read again first, so that the form and the window hold what is.
  change: (company: string) => void;
  withdraw: (company: string) => void;
  // « Exporter » of a row, and what is said once its file is saved; empty before.
  exportOf: (company: string) => void;
  exported: string;
  importing: PartnerCompanyImportViewModel;
  form: PartnerCompanyChangeViewModel | null;
  // The window that confirms a withdrawal, while it is open.
  confirmation: ConfirmationViewModel | null;
  // What was refused before a form or a window was there to say it, or that a change under way is to be saved or cancelled first.
  unread: string | null;
  nodeOf: (...keys: string[]) => FocusNode;
  empty: string | null;
  fields: PartnerCompanyField[];
  // Whether the three fields are filled and no declaration is on its way.
  declarable: boolean;
  refusal: string | null;
  declare: (event: FormEvent) => void;
};

const BLANK = { name: '', issuer: '', administrator: '' };
const FIELDS = [
  { key: 'name', type: 'text', example: 'Lumen Bank' },
  { key: 'issuer', type: 'url', example: 'https://login.lumenbank.example' },
  { key: 'administrator', type: 'email', example: 'marc.roy@lumenbank.example' }
] as const;

export function usePartnerCompaniesViewModel({ api, labels, saveFile }: PartnerCompaniesViewModelInput): PartnerCompaniesViewModel | null {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [companies, setCompanies] = useState<PartnerCompanies | null>(null);
  const [typed, setTyped] = useState(BLANK);
  const [declaring, setDeclaring] = useState(false);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  const [unread, setUnread] = useState<Refusal | null>(null);
  // Whether « Modifier » was chosen while the form open holds what was typed: it stays, and that is said until it closes.
  const [held, setHeld] = useState(false);
  const { nodeOf, focusOn } = useFocus();
  // The zone of one API: a new API, or the end of the screen, closes it.
  const scope = useRef(0);

  useEffect(() => {
    const mine = ++scope.current;
    setCompanies(null);
    api.partnerCompanies().then(read => mine === scope.current && setCompanies(read), () => undefined);
    return () => {
      scope.current++;
    };
  }, [api]);

  // Every answer, unless the screen was left or reads another Foundry: the companies as they now are, or what was refused.
  const whileHere = <T,>({ ask, done, refused }: { ask: Promise<T>; done: (answer: T) => void; refused: (refusal: Refusal) => void }) => {
    const mine = scope.current;
    ask.then(answer => {
      if (mine === scope.current) {
        done(answer);
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        refused(refusalOf(error));
      }
    });
  };
  // What was said of an export or of an import is no longer the last word once another decision is made.
  const decide = <T extends PartnerCompanies>({ ask, done, refused }: Asked<T>) => whileHere({
    ask,
    done: (read: T) => {
      setCompanies(read);
      exporting.forget();
      importing.forget();
      done(read);
    },
    refused
  });
  const refresh = () => whileHere({
    ask: api.partnerCompanies(),
    done: read => {
      setCompanies(read);
      setUnread(null);
      exporting.forget();
    },
    refused: setUnread
  });
  const exporting = usePartnerCompanyExport({ api, label, saveFile, whileHere, onRefused: setUnread });
  const importing = usePartnerCompanyImport({ api, labels, label, whileHere, refresh, nodeOf, focusOn });
  const changing = usePartnerCompanyChange({ api, labels, label, decide, onClosed: company => focusOn(`change:${company}`, 'title') });
  const withdrawing = usePartnerCompanyWithdrawal({
    api, labels, label, decide, onClosed: company => focusOn(`withdraw:${company}`, 'title'), onWithdrawn: () => focusOn('title')
  });
  if (!companies) {
    return null;
  }
  const reading = (start: (company: PartnerCompany, revision: string) => void) => (slug: string) => {
    setUnread(null);
    decide({
      ask: api.partnerCompanies(),
      done: read => {
        const company = read.companies.find(known => known.company === slug);
        if (company?.revision) {
          start(company, company.revision);
        } else {
          focusOn('title');
        }
      },
      refused: setUnread
    });
  };
  const { unsaved } = changing;
  const change = (slug: string) => {
    setHeld(unsaved !== null);
    if (unsaved === null) {
      reading(changing.start)(slug);
    }
  };
  const declare = (event: FormEvent) => {
    event.preventDefault();
    setDeclaring(true);
    setRefusal(null);
    decide({
      ask: api.declarePartnerCompany({ name: typed.name.trim(), issuer: typed.issuer.trim(), administrator: typed.administrator.trim() }),
      done: () => {
        setTyped(BLANK);
        setDeclaring(false);
      },
      refused: refused => {
        setRefusal(refused);
        setDeclaring(false);
      }
    });
  };
  return {
    label,
    rows: partnerCompanyRows(label, companies.companies),
    journal: partnerCompanyJournal(label, companies.decisions),
    change,
    withdraw: reading(withdrawing.start),
    exportOf: slug => {
      setUnread(null);
      exporting.start(slug, companies.companies.find(known => known.company === slug)!.name);
    },
    exported: exporting.exported,
    importing: importing.viewModel,
    form: changing.form,
    confirmation: withdrawing.confirmation,
    unread: held && unsaved ? label('ui.admin.partners.change.unsaved', unsaved) : unread && refusalText(labels, unread),
    nodeOf,
    empty: companies.companies.length === 0 ? label('ui.admin.partners.none') : null,
    fields: FIELDS.map(field => ({
      ...field,
      label: label(`ui.admin.partners.field.${field.key}`),
      value: typed[field.key],
      write: value => setTyped(before => ({ ...before, [field.key]: value }))
    })),
    declarable: !declaring && FIELDS.every(field => typed[field.key].trim() !== ''),
    refusal: refusal && refusalText(labels, refusal),
    declare
  };
}
