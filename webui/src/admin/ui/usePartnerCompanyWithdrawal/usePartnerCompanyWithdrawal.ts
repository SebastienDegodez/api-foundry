import { useState } from 'react';
import type { PartnerCompany } from '../../../shared/kernel/foundry';
import { refusalText, type Refusal } from '../../../shared/kernel/labels';
import { lossOf } from '../../application/admin';
import type { PartnerCompanyChangeInput } from '../usePartnerCompanyChange/usePartnerCompanyChange';

export type PartnerCompanyWithdrawalViewModel = {
  // « Retirer Lumen Bank », the title of the window and the name of the button that confirms.
  title: string;
  loss: string;
  consequence: string;
  cancelLabel: string;
  // While Foundry answers, the button does nothing more but keeps the focus.
  withdrawing: boolean;
  refusal: string | null;
  confirm: () => void;
  cancel: () => void;
};

export type PartnerCompanyWithdrawalInput = PartnerCompanyChangeInput & { onWithdrawn: () => void };

// The window that confirms a withdrawal (« Retirer », FR-603): it says how many APIs the company loses, as Foundry has just
// counted them, and is confirmed with the revision read then.
export function usePartnerCompanyWithdrawal({ api, labels, label, decide, onClosed, onWithdrawn }: PartnerCompanyWithdrawalInput) {
  const [open, setOpen] = useState<{ company: PartnerCompany; revision: string } | null>(null);
  const [withdrawing, setWithdrawing] = useState(false);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  const start = (company: PartnerCompany, revision: string) => {
    setOpen({ company, revision });
    setRefusal(null);
    setWithdrawing(false);
  };
  if (!open) {
    return { start, confirmation: null };
  }
  const { company, revision } = open;
  const confirmation: PartnerCompanyWithdrawalViewModel = {
    title: label('ui.admin.partners.withdraw.title', company.name),
    loss: lossOf(label, company),
    consequence: label('ui.admin.partners.withdraw.consequence'),
    cancelLabel: label('ui.admin.partners.cancel'),
    withdrawing,
    refusal: refusal && refusalText(labels, refusal),
    confirm: () => {
      if (withdrawing) {
        return;
      }
      setWithdrawing(true);
      setRefusal(null);
      decide({
        ask: api.withdrawPartnerCompany(company.company, revision),
        done: () => {
          setOpen(null);
          onWithdrawn();
        },
        refused: refused => {
          setRefusal(refused);
          setWithdrawing(false);
        }
      });
    },
    cancel: () => {
      setOpen(null);
      onClosed(company.company);
    }
  };
  return { start, confirmation };
}
