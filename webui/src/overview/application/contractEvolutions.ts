// The changes of contracts agents propose to the team that owns the API (FR-204), as GET /api/contract-evolutions lists them: who asks for what, why, and
// the exact lines.
import { diffKind, diffLine } from '../../shared/kernel/diff';
import type { ContractEvolution } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { proposedOn } from './proposedContracts';

export type EvolutionRow = {
  key: string;
  // « acme-payments 2.3.0 ».
  api: string;
  // « Karim, of checkout-team, with claude-code ».
  by: string;
  proposed: string;
  reason: string;
  // What unfolds the changes: « Read the 2 changes ».
  read: string;
  changes: { key: number; from: string; lines: { key: number; kind: string; text: string }[] }[];
};

// Another team writes these texts: a character that shows nothing, or that turns the direction of reading, shows as its code.
const visible = (text: string) => text.replace(/\p{Cf}/gu, hidden => `[U+${hidden.codePointAt(0)!.toString(16).toUpperCase().padStart(4, '0')}]`);

export function evolutionRows(label: Label, evolutions: ContractEvolution[]): EvolutionRow[] {
  return evolutions.map(evolution => ({
    key: evolution.id,
    api: `${evolution.api} ${evolution.version}`,
    by: label('ui.overview.contractEvolutions.by', evolution.person, evolution.teamSpace, evolution.agent),
    proposed: proposedOn(label, evolution),
    reason: visible(evolution.reason),
    read: evolution.changes.length === 1
      ? label('ui.overview.contractEvolutions.read.one')
      : label('ui.overview.contractEvolutions.read.many', evolution.changes.length),
    changes: evolution.changes.map((change, key) => ({
      key,
      from: label('ui.overview.contractEvolutions.fromLine', change.line),
      lines: change.lines.map((line, at) => ({ key: at, kind: diffKind(line), text: visible(diffLine(line)) }))
    }))
  }));
}
