import { useState, type FormEvent } from 'react';
import type { PartnerCompanies, PartnerCompany } from '../../../shared/kernel/foundry';
import { refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { refusedField } from '../../application/admin';
import type { AdminGateway } from '../../application/AdminGateway';

type Typed = { name: string; address: string; issuer: string; administrator: string };

export type PartnerCompanyChangeField = {
  key: keyof Typed;
  label: string;
  type: 'text' | 'url' | 'email';
  hint: string | null;
  // Whether the refusal shown is about it.
  refused: boolean;
  value: string;
  write: (value: string) => void;
};

export type PartnerCompanyChangeViewModel = {
  title: string;
  fields: PartnerCompanyChangeField[];
  savable: boolean;
  // While Foundry answers, the button does nothing more but keeps the focus, for Escape and the refusal to come.
  saving: boolean;
  saveLabel: string;
  cancelLabel: string;
  refusal: string | null;
  save: (event: FormEvent) => void;
  cancel: () => void;
};

const FIELDS = [
  { key: 'name', type: 'text', hint: null },
  { key: 'address', type: 'text', hint: 'ui.admin.partners.change.address.hint' },
  { key: 'issuer', type: 'url', hint: 'ui.admin.partners.change.issuer.hint' },
  { key: 'administrator', type: 'email', hint: 'ui.admin.partners.change.administrator.hint' }
] as const;

// What the form holds of a company, before anything is typed.
const held = ({ name, address, issuer, administrator }: PartnerCompany): Typed => ({ name, address, issuer, administrator: administrator ?? '' });

export type Asked<T extends PartnerCompanies = PartnerCompanies> = { ask: Promise<T>; done: (answer: T) => void; refused: (refusal: Refusal) => void };

export type PartnerCompanyChangeInput = {
  api: AdminGateway;
  labels: Labels;
  label: Label;
  // Asks Foundry, and shows its answer unless the screen was left meanwhile.
  decide: (asked: Asked) => void;
  // Called once the form closes, saved or not.
  onClosed: (company: string) => void;
};

// The form that changes a declared company (« Modifier », FR-603), filled with what Nadia read, and sent with the revision she
// read: a decision another administrator made meanwhile is told, never overwritten. A refusal leaves what she typed, and so does
// « Modifier » on another company: `unsaved` names the company whose change is neither saved nor cancelled.
export function usePartnerCompanyChange({ api, labels, label, decide, onClosed }: PartnerCompanyChangeInput) {
  const [open, setOpen] = useState<{ company: PartnerCompany; revision: string; typed: Typed } | null>(null);
  const [saving, setSaving] = useState(false);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  const start = (company: PartnerCompany, revision: string) => {
    setOpen({ company, revision, typed: held(company) });
    setRefusal(null);
    setSaving(false);
  };
  if (!open) {
    return { start, form: null, unsaved: null };
  }
  const { company, revision, typed } = open;
  const close = () => {
    setOpen(null);
    onClosed(company.company);
  };
  const save = (event: FormEvent) => {
    event.preventDefault();
    if (saving) {
      return;
    }
    setSaving(true);
    setRefusal(null);
    decide({
      ask: api.changePartnerCompany(company.company, {
        name: typed.name.trim(), address: typed.address.trim(), issuer: typed.issuer.trim(), administrator: typed.administrator.trim(), revision
      }),
      done: close,
      refused: refused => {
        setRefusal(refused);
        setSaving(false);
      }
    });
  };
  const form: PartnerCompanyChangeViewModel = {
    title: label('ui.admin.partners.change.title', company.name),
    fields: FIELDS.map(({ key, type, hint }) => ({
      key,
      type,
      label: label(`ui.admin.partners.field.${key}`),
      hint: hint && label(hint, `partner:${company.company}`),
      refused: refusedField(refusal?.reason) === key,
      value: typed[key],
      write: value => setOpen(before => before && { ...before, typed: { ...before.typed, [key]: value } })
    })),
    savable: FIELDS.every(({ key }) => typed[key].trim() !== ''),
    saving,
    saveLabel: label('ui.admin.partners.save'),
    cancelLabel: label('ui.admin.partners.cancel'),
    refusal: refusal && refusalText(labels, refusal),
    save,
    cancel: close
  };
  const before = held(company);
  return { start, form, unsaved: FIELDS.some(({ key }) => typed[key] !== before[key]) ? company.name : null };
}
