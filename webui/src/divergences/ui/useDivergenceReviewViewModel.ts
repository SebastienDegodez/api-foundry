// The ViewModel of the divergence detail of an operation (PRD §19): the field-level differences, what the contract declares,
// what the traffic shows, the traces that prove it and « Who is right? » (E2.6, E2.10, E2.13), whose update of the contract
// opens in the preview of the contract correction. While a choice is sent the detail cannot be left; the update previewed
// replaces it until its Back.
import { useCallback, useState } from 'react';
import type { CorrectionPreview, DivergenceFollowUps, FollowUp } from '../../shared/kernel/foundry';
import {
  declaredText, fieldOf, impactText, levelText, observedText, operationImpactText, placeText, traceText, type Operation
} from '../application/divergences';
import { followUpOf, stateText } from '../application/followUp';
import { labelOf, type Labels } from '../../shared/kernel/labels';
import { useFocus, type FocusNode } from '../../shared/useFocus/useFocus';

export type DivergenceReviewViewModelInput = {
  labels: Labels;
  operation: Operation;
  // The divergence the person came for, among those of the operation.
  first?: number | undefined;
  followUps: DivergenceFollowUps | null;
  onAnswered: (answered: FollowUp) => void;
  onBack: () => void;
};

export type DivergenceReviewViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // The update of the contract previewed, which replaces the detail until its Back.
  correcting: CorrectionPreview | null;
  closeCorrection: () => void;
  back: { text: string; disabled: boolean; run: () => void };
  titleNode: FocusNode;
  api: string;
  operation: string;
  impact: { kind: string; text: string };
  chips: { key: string; text: string }[];
  differences: {
    key: string;
    place: string;
    declared: string;
    observed: string;
    impact: { kind: string; text: string };
    level: { kind: string; text: string };
    rule: string;
    followUp: string;
  }[];
  declared: { key: string; place: string; text: string }[];
  observed: {
    key: string;
    field: string;
    place: string;
    text: string;
    traces: { key: string; trace: string; text: string }[];
    none: string | null;
    more: string | null;
  }[];
  followUp: {
    operation: Operation;
    first: number;
    followUps: DivergenceFollowUps | null;
    onAnswered: (answered: FollowUp) => void;
    onPreview: (preview: CorrectionPreview) => void;
    onBusy: (busy: boolean) => void;
  };
};

const TITLE = 'detail-title';

export const useDivergenceReviewViewModel = ({ labels, operation, first = 0, followUps, onAnswered, onBack }: DivergenceReviewViewModelInput): DivergenceReviewViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [update, setUpdate] = useState<CorrectionPreview | null>(null);
  const [following, setFollowing] = useState(false);
  // The focus goes to the title when the detail opens, and again when the preview closes.
  const { nodeOf, focusOn } = useFocus(TITLE);

  return {
    label,
    correcting: update,
    closeCorrection: () => {
      setUpdate(null);
      focusOn(TITLE);
    },
    back: { text: label('ui.tab.audit'), disabled: following, run: () => !following && onBack() },
    titleNode: nodeOf(TITLE),
    api: operation.api,
    operation: operation.operation,
    impact: { kind: operation.impact, text: operationImpactText(label, operation) },
    chips: [
      { key: 'source', text: operation.source },
      { key: 'calls', text: label('ui.divergence.calls', operation.calls) },
      ...(operation.unreadCalls > 0 ? [{ key: 'unread', text: label('ui.divergence.unread', operation.unreadCalls) }] : []),
      ...(operation.unlisted > 0 ? [{ key: 'unlisted', text: label('ui.divergence.unlisted', operation.unlisted) }] : []),
      ...(operation.unnamedFields > 0 ? [{ key: 'unnamed', text: label('ui.divergence.unnamed', operation.unnamedFields) }] : [])
    ],
    differences: operation.divergences.map((divergence, index) => ({
      key: `${index}`,
      place: placeText(divergence),
      declared: declaredText(label, divergence.declared),
      observed: observedText(label, divergence),
      impact: { kind: divergence.impact, text: impactText(label, divergence) },
      level: { kind: divergence.level, text: levelText(label, divergence) },
      rule: divergence.rule,
      followUp: stateText(label, followUpOf(followUps, operation, divergence))
    })),
    declared: operation.divergences.map((divergence, index) => ({
      key: `${index}`, place: placeText(divergence), text: declaredText(label, divergence.declared)
    })),
    observed: operation.divergences.map((divergence, index) => ({
      key: `${index}`,
      field: fieldOf(divergence),
      place: placeText(divergence),
      text: observedText(label, divergence),
      traces: divergence.evidence.map(trace => ({ key: trace, trace, text: traceText(trace) })),
      none: divergence.evidence.length === 0 ? label('ui.divergence.evidence.none') : null,
      more: divergence.evidence.length > 0 && divergence.unlistedEvidence > 0 ? label('ui.divergence.evidence.more', divergence.unlistedEvidence) : null
    })),
    followUp: {
      operation,
      first,
      followUps,
      onAnswered,
      onPreview: setUpdate,
      onBusy: setFollowing
    }
  };
};
