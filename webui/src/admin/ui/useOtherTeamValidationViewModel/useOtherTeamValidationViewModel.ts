// The ViewModel of the validation by another team in the Administration (A4.7): whether it is active, the button that changes it, and who
// decided what, the most recent first. It is a decision that loses nothing: no confirmation is asked. Once refused, it is read again, since
// another administrator may have decided.
import { useEffect, useRef, useState } from 'react';
import type { OtherTeamValidation } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { dayAndTime } from '../../../shared/kernel/written';
import type { AdminGateway } from '../../application/AdminGateway';

export type OtherTeamValidationViewModelInput = {
  api: Pick<AdminGateway, 'otherTeamValidation' | 'decideOtherTeamValidation'>;
  labels: Labels;
  // Whether the person administers the instance: nothing is read for anyone else.
  administers: boolean;
};

export type OtherTeamValidationViewModel = {
  label: Label;
  // Null when it could not be read.
  option: { state: string; toggle: string; act: () => void } | null;
  deciding: boolean;
  journal: { key: string; what: string; trace: string }[];
  // What the last decision did, empty before one.
  said: string;
  refusal: string | null;
};

export function useOtherTeamValidationViewModel({ api, labels, administers }: OtherTeamValidationViewModelInput): OtherTeamValidationViewModel | null {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  const [read, setRead] = useState<OtherTeamValidation | null>(null);
  const [deciding, setDeciding] = useState(false);
  const [said, setSaid] = useState<boolean | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // What was asked through one gateway: another one, or the end of the page, drops the answer.
  const scope = useRef(0);

  useEffect(() => {
    if (!administers) {
      return;
    }
    const mine = ++scope.current;
    api.otherTeamValidation().then(answer => mine === scope.current && setRead(answer), (error: unknown) => mine === scope.current && setRefusal(refusalOf(error)));
    return () => {
      scope.current++;
    };
  }, [api, administers]);
  if (!administers || (!read && !refusal)) {
    return null;
  }

  const decide = (active: boolean) => {
    // The button keeps the focus: it is not disabled while Foundry answers, a second press waits for nothing.
    if (deciding) {
      return;
    }
    const mine = scope.current;
    const answered = (answer: OtherTeamValidation | null, why: Refusal | null) => {
      if (mine !== scope.current) {
        return;
      }
      setRead(before => answer ?? before);
      setRefusal(why);
      setSaid(why ? null : active);
      setDeciding(false);
    };
    setDeciding(true);
    setSaid(null);
    setRefusal(null);
    api.decideOtherTeamValidation(active).then(answer => answered(answer, null), async (error: unknown) => answered(await api.otherTeamValidation().catch(() => null), refusalOf(error)));
  };

  return {
    label,
    option: read && {
      state: label(read.active ? 'ui.admin.claims.others.active' : 'ui.admin.claims.others.disabled'),
      toggle: label(read.active ? 'ui.admin.claims.others.disable' : 'ui.admin.claims.others.enable'),
      act: () => decide(!read.active)
    },
    deciding,
    journal: (read?.decisions ?? []).map(({ person, at, active }, index, all) => ({
      key: String(all.length - index),
      what: label(active ? 'ui.admin.claims.others.journal.enabled' : 'ui.admin.claims.others.journal.disabled'),
      trace: label('ui.admin.spaces.journal.trace', person, dayAndTime(at)?.[0] ?? at)
    })),
    said: said === null ? '' : label(said ? 'ui.admin.claims.others.said.enabled' : 'ui.admin.claims.others.said.disabled'),
    refusal: refusal && refusalText(labels, refusal)
  };
}
