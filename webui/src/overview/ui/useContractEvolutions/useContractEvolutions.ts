import { useState } from 'react';
import { refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { ContractEvolution, SentEvolution } from '../../../shared/kernel/foundry';
import type { OverviewGateway } from '../../application/OverviewGateway';
import {
  decidedText, evolutionRows, sentEvolutionRows, type EvolutionDecided, type EvolutionRow, type SentEvolutionRow
} from '../../application/contractEvolutions';

// The changes of contracts agents propose to the team (FR-204): those to decide, the decided ones apart, and what the last decision did.
export type ContractEvolutionsZone = {
  title: string;
  intro: string;
  waiting: EvolutionRow[];
  decided: { title: string; rows: EvolutionRow[] } | null;
  unavailable: string | null;
  refusal: string | null;
  outcome: EvolutionDecided | null;
  // True while a decision waits for its answer.
  deciding: boolean;
  accept: (key: string) => void;
  reject: (key: string, reason: string) => void;
};

// What became of those the agents of the team proposed.
export type SentEvolutionsZone = { title: string; intro: string; rows: SentEvolutionRow[]; unavailable: string | null };

export type ContractEvolutionsInput = {
  api: OverviewGateway;
  label: Label;
  labels: Labels;
  evolutions: ContractEvolution[] | null;
  sent: SentEvolution[] | null;
  // The answer of a decision, then, whatever it was, what the page has to read again.
  onDecided: (decided: ContractEvolution) => void;
  onSettled: () => void;
};

export function useContractEvolutions({ api, label, labels, evolutions, sent, onDecided, onSettled }: ContractEvolutionsInput): {
  contractEvolutions: ContractEvolutionsZone | null;
  sentEvolutions: SentEvolutionsZone | null;
} {
  const [deciding, setDeciding] = useState(false);
  const [outcome, setOutcome] = useState<ContractEvolution | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);

  const decide = (command: Promise<ContractEvolution>) => {
    setDeciding(true);
    setOutcome(null);
    setRefusal(null);
    command
      .then(
        decided => {
          setOutcome(decided);
          onDecided(decided);
        },
        (error: unknown) => setRefusal(refusalOf(error))
      )
      .finally(() => {
        setDeciding(false);
        onSettled();
      });
  };

  const rows = evolutionRows(label, evolutions ?? []);
  const decided = rows.filter(row => row.decided !== null);
  return {
    contractEvolutions: evolutions?.length === 0 ? null : {
      title: label('ui.overview.contractEvolutions'),
      intro: label('ui.overview.contractEvolutions.intro'),
      waiting: rows.filter(row => row.decided === null),
      decided: decided.length === 0 ? null : {
        title: label(decided.length === 1 ? 'ui.overview.contractEvolutions.decided.one' : 'ui.overview.contractEvolutions.decided.many', decided.length),
        rows: decided
      },
      unavailable: evolutions ? null : label('ui.overview.contractEvolutions.unavailable'),
      refusal: refusal && refusalText(labels, refusal),
      outcome: outcome && decidedText(label, outcome),
      deciding,
      accept: key => decide(api.acceptContractEvolution(key)),
      reject: (key, reason) => decide(api.rejectContractEvolution(key, reason))
    },
    sentEvolutions: sent?.length === 0 ? null : {
      title: label('ui.overview.sentEvolutions'),
      intro: label('ui.overview.sentEvolutions.intro'),
      rows: sentEvolutionRows(label, sent ?? []),
      unavailable: sent ? null : label('ui.overview.sentEvolutions.unavailable')
    }
  };
}
