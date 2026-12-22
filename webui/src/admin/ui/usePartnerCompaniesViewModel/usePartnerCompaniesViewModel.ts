// The ViewModel of the partner companies in the Administration (FR-603): each company the platform welcomes, with the issuer
// that federates its people, its administrator and who declared it when, and the form that declares one. Offered to an
// administrator only: a person Foundry refuses to read them sees nothing of the zone, the shell already showing the refusal
// for the providers. Foundry decides what it admits; a refusal is written under the form, whose fields stay filled.
import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import type { PartnerCompanies } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { AdminGateway } from '../../application/AdminGateway';
import { partnerCompanyRows, type PartnerCompanyRow } from '../../application/admin';

export type PartnerCompaniesViewModelInput = { api: AdminGateway; labels: Labels };

export type PartnerCompanyField = { key: 'name' | 'issuer' | 'administrator'; label: string; type: 'text' | 'url' | 'email'; example: string; value: string; write: (value: string) => void };

export type PartnerCompaniesViewModel = {
  label: Label;
  rows: PartnerCompanyRow[];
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

export function usePartnerCompaniesViewModel({ api, labels }: PartnerCompaniesViewModelInput): PartnerCompaniesViewModel | null {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [companies, setCompanies] = useState<PartnerCompanies | null>(null);
  const [typed, setTyped] = useState(BLANK);
  const [declaring, setDeclaring] = useState(false);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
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

  if (!companies) {
    return null;
  }
  const declare = (event: FormEvent) => {
    event.preventDefault();
    const mine = scope.current;
    setDeclaring(true);
    setRefusal(null);
    api.declarePartnerCompany({ name: typed.name.trim(), issuer: typed.issuer.trim(), administrator: typed.administrator.trim() }).then(read => {
      if (mine === scope.current) {
        setCompanies(read);
        setTyped(BLANK);
        setDeclaring(false);
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        setRefusal(refusalOf(error));
        setDeclaring(false);
      }
    });
  };
  return {
    label,
    rows: partnerCompanyRows(label, companies.companies),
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
