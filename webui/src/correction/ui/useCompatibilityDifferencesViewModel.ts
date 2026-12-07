// The ViewModel of the field-level differences of a fixed contract (PRD §19, Détail d'un écart, zones 1 and 2; E1.14): for
// each operation, its title with the chip of its worst verdict (« POST /orders ✕ Breaking »), what it was read from and
// how it was compared, then each classified change as a row: the field, what the current contract says of it, what the
// fixed contract says, and the impact for its consumers. Every figure comes from diff.classifier v1, through the preview
// the HTTP resources return.
import type { CorrectionPreview } from '../../shared/application/FoundryApi';
import { fieldDifferences, suggestedVersion, verdictMark } from '../../shared/application/correction';
import { labelOf, type Labels } from '../../shared/application/labels';

export type CompatibilityDifferencesViewModelInput = {
  labels: Labels;
  // The screen the correction came from, named in the crumb.
  crumb: string;
  preview: Pick<CorrectionPreview, 'apiName' | 'apiVersion' | 'source' | 'path' | 'compatibility'>;
  // Back to the preview of the correction, and out to the screen that opened it.
  onBack: () => void;
  onAudit: () => void;
};

export type CompatibilityDifferencesViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  api: string;
  crumb: string;
  back: () => void;
  audit: () => void;
  chips: { source: string; path: string; compared: string; version: string };
  blocks: {
    operation: string;
    verdict: string;
    text: string;
    rows: { key: string; field: string; contract: string; proposed: string; verdict: string; text: string }[];
  }[];
  // What replaces the blocks when no change was classified.
  none: string;
};

export const useCompatibilityDifferencesViewModel = ({
  labels, crumb, preview, onBack, onAudit
}: CompatibilityDifferencesViewModelInput): CompatibilityDifferencesViewModel => {
  const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
  const { compatibility } = preview;
  return {
    label,
    crumb,
    api: `${preview.apiName} ${preview.apiVersion}`,
    back: onBack,
    audit: onAudit,
    chips: {
      source: label('ui.differences.source', label(`ui.audit.source.kind.${preview.source}`)),
      path: preview.path,
      compared: label('ui.differences.compared', compatibility.algorithm),
      version: suggestedVersion(label, compatibility)
    },
    blocks: fieldDifferences(label, compatibility).map(block => ({
      operation: block.operation,
      verdict: block.verdict,
      text: `${verdictMark(block.verdict)} ${block.label}`,
      rows: block.rows.map((row, index) => ({
        key: `${index}`,
        field: row.field,
        contract: row.contract,
        proposed: row.proposed,
        verdict: row.verdict,
        text: `${verdictMark(row.verdict)} ${row.label}`
      }))
    })),
    none: compatibility.compatibility === 'unavailable' ? label('ui.compatibility.unavailable') : label('ui.compatibility.none')
  };
};
