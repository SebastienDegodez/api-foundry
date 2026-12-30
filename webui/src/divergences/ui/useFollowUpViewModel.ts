// The ViewModel of « Who is right? », zone 5 of the divergence detail (PRD §19; E2.10, E2.6, principle 1): the person picks
// one divergence of the operation and says the contract is outdated (Foundry previews the minimal update of the contract as
// a pull request she opens), or the implementation looks wrong (Foundry proposes Microcks' test of the operation and changes
// nothing), or ignores the divergence's rule for this API. Each choice is journaled under her name by Foundry; Foundry never
// judges the implementation itself.
//
// A choice is a write: while it runs the divergence, the choice and the buttons are disabled (and the screen disables its
// Back), so that nothing the person does next changes what it was sent for, and its answer is always shown. Every action
// targets the divergence the select shows at the click. The answer of a screen that ended is dropped.
import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import type { CorrectionPreview, DivergenceFollowUps, FollowUp, MicrocksTestProposal } from '../../shared/kernel/foundry';
import type { DivergencesGateway } from '../application/DivergencesGateway';
import { placeText, type Operation } from '../application/divergences';
import {
  CONTRACT_OUTDATED, IMPLEMENTATION_SUSPECT, RULE_IGNORED, decidedText, externalAddress, followUpOf, reference, stateText
} from '../application/followUp';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../shared/kernel/labels';

export type FollowUpViewModelInput = {
  api: DivergencesGateway;
  labels: Labels;
  operation: Operation;
  // Which divergence of the operation is asked about first.
  first?: number | undefined;
  followUps: DivergenceFollowUps | null;
  // The follow-up Foundry answered to a decision.
  onAnswered: (answered: FollowUp) => void;
  // The update of the contract, previewed.
  onPreview: (preview: CorrectionPreview) => void;
  // A choice is being sent (or is not any more).
  onBusy: (busy: boolean) => void;
  onRefusal: (refusal: Refusal | null) => void;
};

export type FollowUpViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  divergence: { value: number; busy: boolean; options: { key: string; text: string }[]; choose: (index: number) => void; state: string | null };
  choices: { value: string; checked: boolean; disabled: boolean; text: string; hint: string; hintId: string; choose: () => void }[];
  follow: { text: string; disabled: boolean; run: () => void };
  ignore: { text: string; disabled: boolean; run: () => void };
  decided: string | null;
  proposal: { heading: string; service: string; link: { href: string | null; text: string }; unchanged: string } | null;
};

export const useFollowUpViewModel = ({ api, labels, operation, first = 0, followUps, onAnswered, onPreview, onBusy, onRefusal }: FollowUpViewModelInput): FollowUpViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [chosen, setChosen] = useState(first);
  const [choice, setChoice] = useState(CONTRACT_OUTDATED);
  const [proposal, setProposal] = useState<MicrocksTestProposal | null>(null);
  const [busy, setBusy] = useState(false);

  const now = useRef({ api, operation, chosen, choice, onAnswered, onPreview, onBusy, onRefusal });
  // Written during the commit, before any answer or click reads it (handlers read it too: no useEffectEvent).
  useLayoutEffect(() => {
    now.current = { api, operation, chosen, choice, onAnswered, onPreview, onBusy, onRefusal };
  }, [api, operation, chosen, choice, onAnswered, onPreview, onBusy, onRefusal]);
  const alive = useRef(true);
  const sending = useRef(false);
  useEffect(() => {
    alive.current = true;
    return () => {
      alive.current = false;
      // The screen ends with its choice: nothing is left running for the screen above to wait for.
      if (sending.current) {
        sending.current = false;
        now.current.onBusy(false);
      }
    };
  }, []);

  // The divergence the select shows now, at the click.
  const divergenceNow = () => now.current.operation.divergences[now.current.chosen] ?? now.current.operation.divergences[0];

  async function send(decision: string, afterwards: (target: Operation) => Promise<void>) {
    const target = now.current.operation;
    const decided = divergenceNow();
    if (sending.current || !decided) {
      return;
    }
    sending.current = true;
    setBusy(true);
    setProposal(null);
    now.current.onBusy(true);
    try {
      const answered = await now.current.api.decideDivergence(reference(target, decided), decision);
      if (!alive.current) {
        return;
      }
      now.current.onAnswered(answered);
      await afterwards(target);
    } catch (error) {
      if (alive.current) {
        now.current.onRefusal(refusalOf(error));
      }
    } finally {
      if (sending.current) {
        sending.current = false;
        now.current.onBusy(false);
      }
      if (alive.current) {
        setBusy(false);
      }
    }
  }

  async function follow() {
    const decision = now.current.choice;
    await send(decision, async target => {
      if (decision === CONTRACT_OUTDATED) {
        const preview = await now.current.api.divergenceContractUpdate(target.apiName, target.apiVersion);
        if (alive.current) {
          now.current.onPreview(preview);
        }
      } else {
        const proposed = await now.current.api.divergenceTestProposal(target.apiName, target.apiVersion, target.operation);
        if (alive.current) {
          setProposal(proposed);
        }
      }
    });
  }

  const divergence = operation.divergences[chosen] ?? operation.divergences[0];
  const followUp = divergence ? followUpOf(followUps, operation, divergence) : null;
  const decided = decidedText(label, followUp);
  const radio = (value: string, key: string, hint: string) => ({
    value,
    checked: choice === value,
    disabled: busy,
    text: label(key),
    hint: label(hint),
    hintId: `choice-${value === CONTRACT_OUTDATED ? 'contract' : 'implementation'}-hint`,
    choose: () => setChoice(value)
  });

  return {
    label,
    divergence: {
      value: operation.divergences[chosen] ? chosen : 0,
      busy,
      options: operation.divergences.map((listed, index) => ({ key: `${index}`, text: placeText(listed) })),
      choose: index => {
        if (!sending.current) {
          setChosen(index);
          setProposal(null);
        }
      },
      state: followUp ? stateText(label, followUp) : null
    },
    choices: [
      radio(CONTRACT_OUTDATED, 'ui.followUp.contractOutdated', 'ui.followUp.contractOutdated.hint'),
      radio(IMPLEMENTATION_SUSPECT, 'ui.followUp.implementationSuspect', 'ui.followUp.implementationSuspect.hint')
    ],
    follow: {
      text: label(choice === CONTRACT_OUTDATED ? 'ui.followUp.createPr' : 'ui.followUp.proposeTest'),
      disabled: busy,
      run: () => void follow()
    },
    ignore: { text: label('ui.followUp.ignoreRule'), disabled: busy, run: () => void send(RULE_IGNORED, async () => undefined) },
    decided: decided || null,
    proposal: proposal
      ? {
          heading: label('ui.followUp.test.heading', proposal.operation),
          service: label('ui.followUp.test.service', proposal.service),
          link: { href: externalAddress(proposal.address), text: label('ui.followUp.test.link', proposal.operation) },
          unchanged: label('ui.followUp.test.unchanged')
        }
      : null
  };
};
