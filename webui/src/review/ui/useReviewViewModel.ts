// The ViewModel of the Review screen (PRD §19, Revue des exemples; E5.1): the header of the proposal (zone 1), the
// filters by technique (zone 2), the examples with their technique, value origins, trace and decision (zone 3), the
// preview of the selected example (zone 4), why it is there (zone 5) and the delivery bar (zone 6). Accept, Correct and
// Reject each run one use case, the same one as « foundry review accept | correct | reject » (E5.4). The editor of an
// example asks Foundry at each keystroke what the contract says of the value typed, shows the refusal under its field
// and blocks Accept while a value is refused; zone 4 follows the values typed (E5.5).
// In zone 1, « Regenerate AI » sends the generation of this proposal again, asking the AI about every gap instead of
// taking again what it already wrote (E1.7, 2nd sentence); shown only when an example holds a value of the AI and
// nothing of the proposal is decided nor approved yet.
// Every answer is dropped when a later one was asked for, or when the screen moved to another proposal: a slow answer
// never overwrites what the person sees now.
// Zone 6 opens the Preview: « Open preview » always, « Open PR » (named after the forge of the first repository the team
// space reaches) only while an example is accepted and a repository is reached; why not is written under the bar.
import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react';
import type { AutomaticMerge, DecisionEntry, ItemKey, Repository, ReviewedProposal, TeamSettings } from '../../shared/kernel/foundry';
import type { ReviewGateway } from '../application/ReviewGateway';
import { offeredRegeneration, type Regeneration } from '../../shared/application/aiRegeneration';
import { asEdited, blocked, changes, CHECKING, latestOnly, verdictOf, type Verdict } from '../application/editor';
import { forgeName } from '../../shared/application/forge';
import { editedSummary, exampleSummaries, type ExampleSummary } from '../application/examples';
import type { ApiProtocolBadge } from '../../shared/ApiChip/ApiChip';
import { protocolText } from '../../shared/kernel/apiFacts';
import { citation, labelOf, refusalOf, refusalText, techniqueLabel, type Labels, type Refusal } from '../../shared/kernel/labels';
import {
  automaticAcceptance,
  automaticMerge,
  automaticMergeLine,
  clockTime,
  confidenceOf,
  corrected,
  fieldOf,
  itemKey,
  latestDecisions,
  numbered,
  observedCallsText,
  originKinds,
  fieldsNotAsked,
  notesOfOneField,
  outsideContractFields,
  shown,
  techniqueFilters,
  techniqueSubtitle,
  valuesByOrigin,
  wrapPoints
} from '../application/review';
import { aiGenerated, pullRequestUnavailable, tally } from '../../shared/application/review';

// How long typing pauses before Foundry is asked what the contract says of the value typed.
export const WAIT = 200;

// The badge of the APIs that are not REST.
const PROTOCOL_TONES: Record<string, ApiProtocolBadge['tone']> = { EVENT: 'event', GRAPHQL: 'graphql', GRPC: 'grpc' };

const SOURCES = ['contract', 'gherkin', 'dictionary', 'memory', 'generators', 'ai'];

export type ReviewViewModelInput = {
  api: ReviewGateway;
  labels: Labels;
  language: string;
  settings: TeamSettings | null;
  proposalId: string;
  // « <operation> <item name> »: the item a review link names, selected once the proposal is shown.
  focusItem?: string | null | undefined;
  // How to send again the generation that created this proposal, when the screen knows it.
  regeneration: Regeneration | null;
  // The proposal a regeneration created replaces the one shown.
  onRegenerated: (regeneration: Regeneration) => void;
  // The withdrawal proposal the person opened replaces the one shown: every later action targets it.
  onOpened: (proposalId: string) => void;
  // The proposal asked for could not be read at all (unknown, refused): there is nothing to review.
  onUnavailable: (refusal: Refusal) => void;
  // A proposal was read: how many of its examples wait for a person, which the navigation counts.
  onChanged: (pending: number) => void;
  onRefusal: (refusal: Refusal | null) => void;
  // The repositories the team space reaches, where a pull request may be opened: null until asked, and why they could
  // not be read.
  repositories: Repository[] | null;
  repositoriesRefused: Refusal | null;
  // Opens the Preview of the proposal shown, from where the pull request is opened.
  onPreview: () => void;
};

export type FieldRow = {
  id: string;
  path: string;
  value: string;
  invalid: boolean;
  describedBy: string | undefined;
  conformance: { id: string; tone: string; text: string } | null;
  refused: boolean;
  change: (text: string) => void;
};

export type EditorView = {
  heading: string;
  fields: FieldRow[];
  nothing: boolean;
  blocked: boolean;
  acceptCorrected: () => void;
  save: () => void;
  cancel: () => void;
};

export type RejecterView = {
  heading: string;
  reason: string;
  setReason: (reason: string) => void;
  disabled: boolean;
  submit: () => void;
  cancel: () => void;
};

export type ItemRow = {
  key: string;
  number: number;
  operation: string;
  // The operation cut where it may wrap.
  operationParts: string[];
  itemName: string;
  decision: string;
  selected: boolean;
  ai: boolean;
  outside: string | null;
  technique: string;
  subtitle: string;
  algorithm: string | null;
  origins: { kind: string; text: string }[];
  // The scenario reference also comes cut where it may wrap.
  trace: { kind: 'scenario'; text: string; parts: string[] } | { kind: 'calls' | 'none'; text: string };
  score: { value: string | null; below: boolean; belowText: string };
  corrected: boolean;
  pending: boolean;
  decided: { text: string; cancellable: boolean; reason: string | null } | null;
  select: () => void;
  accept: () => void;
  edit: () => void;
  startRejecting: () => void;
  cancelAcceptance: () => void;
  editor: EditorView | null;
  rejecter: RejecterView | null;
};

export type ReviewViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // False until the proposal is read.
  loaded: boolean;
  header: {
    apiName: string;
    apiVersion: string;
    // The word of the protocol of an Events API, null for a REST one.
    protocol: ApiProtocolBadge | null;
    proposalId: string;
    seed: string;
    autoAccept: { tone: string; text: string };
    autoMerge: { tone: string; text: string };
    regenerate: { disabled: boolean; run: () => void } | null;
  };
  mergeLine: { tone: string; text: string; address: string | null } | null;
  withdrawal: { open: () => void } | null;
  filters: { key: string; text: string; count: number; pressed: boolean; choose: () => void }[];
  thresholdInvalid: string | null;
  rows: ItemRow[];
  proposalNotes: string[];
  notices: string[];
  uncovered: { heading: string; lines: string[] };
  preview: { heading: string; example: ExampleSummary | null };
  why: {
    reasons: { key: string; code: string | null; text: string; tone: string }[];
    confidence: {
      below: boolean;
      heading: string;
      belowHeading: string | null;
      none: boolean;
      shares: { kind: string; origin: string; text: string; contribution: string }[];
      weights: string;
    };
    allValues: { summary: string; values: { path: string; text: string }[] };
  } | null;
  sources: string[];
  delivery: {
    accepted: string;
    rejected: string;
    pending: string;
    withdrawn: string | null;
    approved: boolean;
    download: string;
    approve: () => void;
    openPreview: () => void;
    pullRequest: { text: string; disabled: boolean; describedBy: string | undefined; open: () => void };
    unavailable: { alert: boolean; text: string } | null;
  };
};

export const useReviewViewModel = ({
  api, labels, language, settings, proposalId, focusItem, regeneration, onRegenerated, onOpened, onUnavailable, onChanged, onRefusal,
  repositories, repositoriesRefused, onPreview
}: ReviewViewModelInput): ReviewViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const notify = useRef({ onRegenerated, onOpened, onUnavailable, onChanged, onRefusal, onPreview });
  useLayoutEffect(() => {
    notify.current = { onRegenerated, onOpened, onUnavailable, onChanged, onRefusal, onPreview };
  }, [onRegenerated, onOpened, onUnavailable, onChanged, onRefusal, onPreview]);
  const refuse = (error: unknown) => notify.current.onRefusal(refusalOf(error));

  const [proposal, setProposal] = useState<ReviewedProposal | null>(null);
  const [decisions, setDecisions] = useState<DecisionEntry[]>([]);
  const [merge, setMerge] = useState<AutomaticMerge | null>(null);
  const [withdrawal, setWithdrawal] = useState<string | null>(null);
  const [regenerating, setRegenerating] = useState(false);
  const [technique, setTechnique] = useState<string | null>(null);
  const [selectedKey, setSelectedKey] = useState<string | null>(null);
  const [editing, setEditing] = useState<string | null>(null);
  const [corrections, setCorrections] = useState<Record<string, string>>({});
  const [verdicts, setVerdicts] = useState<Record<string, Verdict>>({});
  const [rejecting, setRejecting] = useState<string | null>(null);
  const [reason, setReason] = useState('');

  // Each reading of a proposal takes a number: only the latest one shows its answer.
  const showing = useRef(0);
  // The screen of one proposal: a change of proposal or of API, or the end of the screen, closes it.
  const scope = useRef(0);
  const turns = useRef(latestOnly());
  const timers = useRef<Record<string, ReturnType<typeof setTimeout>>>({});
  const editingNow = useRef<string | null>(null);
  // Each opening of an editor takes a number: the answers asked for an editor closed since are dropped.
  const editorSession = useRef(0);
  const regeneratingNow = useRef(false);
  const correctionsNow = useRef<Record<string, string>>({});
  // Whether this proposal was shown once: only a failure of the first reading leaves the screen.
  const shownOnce = useRef(false);
  // The proposal the review link named, whose item is selected once.
  const focusedFor = useRef<string | null>(null);

  const putEditing = (next: string | null) => {
    editingNow.current = next;
    editorSession.current++;
    setEditing(next);
  };
  const putCorrections = (next: Record<string, string>) => {
    correctionsNow.current = next;
    setCorrections(next);
  };
  const clearTimers = () => {
    Object.values(timers.current).forEach(clearTimeout);
    timers.current = {};
  };

  // Reads a proposal and what goes with it (its journal and the state of its automatic merge) and shows them together;
  // whether the answer was shown, so that an action that needs the previous one stops when it was not.
  const show = useCallback(
    async (read: () => Promise<ReviewedProposal>, onFailure?: (error: unknown) => void): Promise<boolean> => {
      const mine = ++showing.current;
      try {
        const fetched = await read();
        if (mine !== showing.current) {
          return false;
        }
        let journalRefusal: unknown = null;
        const [journal, automatic] = await Promise.all([
          api.decisions(fetched.proposalId).catch((error: unknown) => {
            journalRefusal = error;
            return { entries: [] as DecisionEntry[] };
          }),
          api.automaticMerge(fetched.proposalId).catch(() => null)
        ]);
        if (mine !== showing.current) {
          return false;
        }
        setProposal(fetched);
        setDecisions(journal.entries);
        setMerge(automatic);
        shownOnce.current = true;
        if (journalRefusal) {
          refuse(journalRefusal);
        } else {
          notify.current.onRefusal(null);
        }
        notify.current.onChanged(tally(fetched.items).pending);
        return true;
      } catch (error) {
        if (mine === showing.current) {
          refuse(error);
          onFailure?.(error);
        }
        return false;
      }
    },
    [api]
  );

  // A new proposal starts without what was typed for the previous one.
  useEffect(() => {
    const mine = ++scope.current;
    showing.current++;
    shownOnce.current = false;
    setProposal(null);
    setWithdrawal(null);
    setTechnique(null);
    setSelectedKey(null);
    setRejecting(null);
    setReason('');
    putEditing(null);
    putCorrections({});
    setVerdicts({});
    clearTimers();
    return () => {
      if (scope.current === mine) {
        scope.current++;
      }
      showing.current++;
      clearTimers();
    };
  }, [api, proposalId]);

  // The proposal asked for, again when the language changes (its texts are written in it).
  useEffect(() => {
    void show(() => api.proposal(proposalId), error => {
      if (!shownOnce.current) {
        notify.current.onUnavailable(refusalOf(error));
      }
    });
  }, [api, proposalId, language, show]);

  const items = useMemo(() => numbered(proposal?.items ?? []), [proposal]);
  type Numbered = (typeof items)[number];
  const filters = useMemo(() => techniqueFilters(items), [items]);
  const visible = useMemo(() => shown(items, technique), [items, technique]);
  const latest = useMemo(() => latestDecisions(decisions), [decisions]);
  const counts = useMemo(() => tally(items), [items]);
  const selected = items.find(item => itemKey(item) === selectedKey) ?? items[0];
  const summaries = useMemo(() => exampleSummaries(proposal?.files ?? [], items), [proposal, items]);

  useEffect(() => {
    if (focusItem && focusedFor.current !== proposalId && items.some(item => itemKey(item) === focusItem)) {
      focusedFor.current = proposalId;
      setSelectedKey(focusItem);
    }
  }, [focusItem, items, proposalId]);

  // What is decided is read again from Foundry: a decision answered after a later one is dropped.
  async function decide(read: () => Promise<ReviewedProposal>): Promise<boolean> {
    const mine = scope.current;
    const done = await show(read);
    return done && mine === scope.current;
  }

  async function saveCorrections(item: Numbered): Promise<boolean> {
    for (const [path, value] of Object.entries(changes(item, correctionsNow.current))) {
      if (!(await decide(() => api.correctItem(proposalId, item, path, value)))) {
        return false;
      }
    }
    putEditing(null);
    return true;
  }

  async function acceptCorrected(item: Numbered) {
    if (await saveCorrections(item)) {
      await decide(() => api.acceptItem(proposalId, item));
    }
  }

  async function reject(item: ItemKey) {
    if (await decide(() => api.rejectItem(proposalId, item, reason))) {
      setRejecting(null);
    }
  }

  async function cancelAcceptance(item: ItemKey) {
    const mine = scope.current;
    let withdrawalProposalId: string | null = null;
    const done = await show(async () => {
      const answer = await api.cancelAcceptance(proposalId, item);
      withdrawalProposalId = answer.withdrawalProposalId;
      return answer.proposal;
    });
    if (done && mine === scope.current) {
      setWithdrawal(withdrawalProposalId);
    }
  }

  // Each keystroke asks Foundry what the contract says of the value typed, once typing pauses; only the answer to the
  // latest keystroke of this field of this example counts. Accept waits for it.
  async function ask(item: ItemKey, path: string) {
    const mine = scope.current;
    const session = editorSession.current;
    const current = turns.current.ask(`${itemKey(item)} ${path}`);
    const stillAsked = () => current() && mine === scope.current && session === editorSession.current;
    try {
      const answer = await api.validateValue(proposalId, item, path, correctionsNow.current[path] ?? '');
      if (stillAsked()) {
        setVerdicts(known => ({ ...known, [path]: verdictOf(answer) }));
      }
    } catch (error) {
      if (stillAsked()) {
        setVerdicts(known => ({ ...known, [path]: { state: 'refused', messages: [refusalText(labels, refusalOf(error))] } }));
      }
    }
  }

  function check(item: ItemKey, path: string) {
    setVerdicts(known => ({ ...known, [path]: CHECKING }));
    clearTimeout(timers.current[path]);
    timers.current[path] = setTimeout(() => void ask(item, path), WAIT);
  }

  function startEditing(item: Numbered) {
    setRejecting(null);
    putEditing(itemKey(item));
    setSelectedKey(itemKey(item));
    putCorrections(Object.fromEntries(item.values.map(value => [value.path, value.value])));
    clearTimers();
    setVerdicts({});
  }

  function startRejecting(item: ItemKey) {
    putEditing(null);
    setRejecting(itemKey(item));
    setReason('');
  }

  const offered = offeredRegeneration(regeneration, proposal);
  async function regenerateAi() {
    // Both the button and a double click wait for the answer: the AI is never paid twice.
    if (!offered || !regeneration || regeneratingNow.current) {
      return;
    }
    const mine = scope.current;
    regeneratingNow.current = true;
    setRegenerating(true);
    try {
      const created = await offered();
      if (mine === scope.current) {
        notify.current.onRegenerated({ ...regeneration, proposalId: created.proposalId });
      }
    } catch (error) {
      if (mine === scope.current) {
        refuse(error);
      }
    } finally {
      regeneratingNow.current = false;
      if (mine === scope.current) {
        setRegenerating(false);
      }
    }
  }

  function openWithdrawal() {
    const opened = withdrawal;
    setWithdrawal(null);
    if (opened) {
      notify.current.onOpened(opened);
    }
  }

  const verdictText = (verdict: Verdict) =>
    verdict.state === 'conforms'
      ? `✓ ${label('ui.correct.conforms')}`
      : verdict.state === 'checking' ? label('ui.correct.checking') : verdict.messages.join('; ');

  // The preview of the selected example follows the values typed while it is edited.
  const example: ExampleSummary | null = !selected
    ? null
    : editing === itemKey(selected)
      ? editedSummary(proposal?.files ?? [], selected, changes(selected, corrections))
      : (summaries.get(itemKey(selected)) ?? null);
  const editorBlocked = blocked(verdicts);

  const rowOf = (item: Numbered): ItemRow => {
    const key = itemKey(item);
    const entry = latest.get(key);
    const confidence = confidenceOf(item);
    const isEditing = editing === key;
    const subtitle = techniqueSubtitle(isEditing ? asEdited(item, corrections) : item, summaries.get(key)?.status);
    return {
      key,
      number: item.number,
      operation: item.operation,
      operationParts: wrapPoints(item.operation),
      itemName: item.itemName,
      decision: item.decision,
      selected: !!selected && key === itemKey(selected),
      ai: aiGenerated(item),
      outside: outsideContractFields(item).length > 0 ? label('ui.review.outsideContract', outsideContractFields(item).join(', ')) : null,
      technique: techniqueLabel(labels, item.technique),
      subtitle,
      algorithm: item.algorithm,
      origins: originKinds(item).map(kind => ({ kind, text: label(`ui.origin.kind.${kind}`) })),
      trace: item.scenario
        ? { kind: 'scenario', text: item.scenario.reference, parts: wrapPoints(item.scenario.reference) }
        : item.observedCalls ? { kind: 'calls', text: observedCallsText(label, item) } : { kind: 'none', text: '—' },
      score: {
        value: confidence.score,
        below: confidence.belowThreshold,
        belowText: label('ui.review.score.below', proposal?.threshold)
      },
      corrected: corrected(item),
      pending: item.decision === 'pending',
      decided: item.decision === 'pending'
        ? null
        : {
            text: label(
              `ui.decision.${item.decision}.by`,
              ...(entry ? [entry.reviewer ?? '—', entry.decidedAt ? clockTime(entry.decidedAt, language) : '—'] : ['—', '—'])
            ),
            // Only an acceptance of the rule still standing: a withdrawn one is cancelled once (E4.3).
            cancellable: item.decision === 'automatically_accepted',
            reason: item.decision === 'rejected' && entry?.reason ? label('ui.decision.reason', entry.reason) : null
          },
      select: () => setSelectedKey(key),
      accept: () => void decide(() => api.acceptItem(proposalId, item)),
      edit: () => startEditing(item),
      startRejecting: () => startRejecting(item),
      cancelAcceptance: () => void cancelAcceptance(item),
      editor: isEditing
        ? {
            heading: label('ui.correct.heading', item.itemName),
            fields: item.values.map((value, index) => {
              const verdict = verdicts[value.path];
              return {
                id: `edit-${item.number}-${index}`,
                path: value.path,
                value: corrections[value.path] ?? '',
                invalid: verdict?.state === 'refused',
                describedBy: verdict ? `verdict-${item.number}-${index}` : undefined,
                conformance: verdict ? { id: `verdict-${item.number}-${index}`, tone: verdict.state, text: verdictText(verdict) } : null,
                refused: verdict?.state === 'refused',
                change: (text: string) => {
                  putCorrections({ ...correctionsNow.current, [value.path]: text });
                  check(item, value.path);
                }
              };
            }),
            nothing: item.values.length === 0,
            blocked: editorBlocked,
            acceptCorrected: () => void acceptCorrected(item),
            save: () => void saveCorrections(item),
            cancel: () => putEditing(null)
          }
        : null,
      rejecter: rejecting === key
        ? {
            heading: label('ui.reject.heading', item.itemName),
            reason,
            setReason,
            disabled: reason.trim() === '',
            submit: () => void reject(item),
            cancel: () => setRejecting(null)
          }
        : null
    };
  };

  const autoAccept = automaticAcceptance(proposal);
  const autoMerge = automaticMerge(merge);
  const mergeLine = automaticMergeLine(merge);
  const confidence = selected ? confidenceOf(selected) : null;
  const unavailable = repositories ? pullRequestUnavailable(counts, repositories) : null;

  return {
    label,
    loaded: proposal !== null,
    header: {
      apiName: proposal?.apiName ?? '',
      apiVersion: proposal?.apiVersion ?? '',
      protocol: proposal && proposal.protocol in PROTOCOL_TONES ? { tone: PROTOCOL_TONES[proposal.protocol]!, text: protocolText(label, proposal.protocol) } : null,
      proposalId: proposal?.proposalId ?? proposalId,
      seed: settings?.seed ?? '—',
      autoAccept: {
        tone: autoAccept,
        text: autoAccept === 'on'
          ? label('ui.review.autoAcceptOn', proposal?.threshold)
          : label(autoAccept === 'paused' ? 'ui.review.autoAcceptPaused' : 'ui.review.autoAcceptOff')
      },
      autoMerge: { tone: autoMerge, text: label(autoMerge === 'on' ? 'ui.review.autoMergeOn' : 'ui.review.autoMergeOff') },
      regenerate: offered ? { disabled: regenerating, run: () => void regenerateAi() } : null
    },
    mergeLine: mergeLine
      ? {
          tone: mergeLine.state,
          text: mergeLine.state === 'stopped'
            ? label(mergeLine.key, label(mergeLine.parameters[0] ?? ''), mergeLine.parameters[1])
            : label(mergeLine.key, ...mergeLine.parameters),
          address: merge?.address ?? null
        }
      : null,
    withdrawal: withdrawal ? { open: openWithdrawal } : null,
    filters: filters.map(filter => ({
      key: filter.technique ?? 'all',
      text: filter.technique ? techniqueLabel(labels, filter.technique) : label('ui.review.all'),
      count: filter.count,
      pressed: technique === filter.technique,
      choose: () => setTechnique(filter.technique)
    })),
    thresholdInvalid: proposal?.thresholdInvalid ? label('ui.review.score.thresholdInvalid', proposal.threshold) : null,
    rows: visible.map(rowOf),
    // The note of a switched-off technique carries its code: it is written by the name the person reads.
    proposalNotes: (proposal?.notes ?? []).map(note => label(`ui.proposalNote.${note.reason}`, ...(note.reason === 'DisabledTechnique'
      ? note.parameters.map(code => techniqueLabel(labels, code))
      : note.parameters))),
    notices: (proposal?.notices ?? []).map(notice => label('ui.notice', notice.operation, notice.message)),
    uncovered: {
      heading: label('ui.uncovered.count', proposal?.uncovered.length ?? 0),
      lines: (proposal?.uncovered ?? []).map(gap =>
        label('ui.gap', gap.operation, gap.field || label('ui.gap.operation'), citation(labels, gap), gap.message))
    },
    preview: { heading: label('ui.review.preview', selected?.itemName ?? ''), example },
    why: selected && confidence
      ? {
          reasons: [
            { key: 'technique', code: selected.algorithm, text: techniqueLabel(labels, selected.technique), tone: '' },
            ...valuesByOrigin(selected).map(group => ({
              key: `origin ${group.kind}`,
              code: null,
              text: label('ui.review.valueFrom', group.fields.join(', '), label(`ui.origin.kind.${group.kind}`)),
              tone: ''
            })),
            ...(fieldsNotAsked(selected).length > 0
              ? [{ key: 'notAsked', code: null, text: `${fieldsNotAsked(selected).join(', ')}: ${label('ui.note.FieldsNotAsked')}`, tone: 'note' }]
              : []),
            ...notesOfOneField(selected.notes).map((note, index) => ({
              key: `note ${index}`, code: null, text: `${fieldOf(note.path)}: ${label(`ui.note.${note.reason}`)}`, tone: 'note'
            })),
            ...(selected.scenario
              ? [{ key: 'scenario', code: null, text: label('ui.review.scenario', selected.scenario.reference), tone: '' }]
              : []),
            ...(selected.observedCalls
              ? [{ key: 'calls', code: null, text: label('ui.review.observedCalls.why', observedCallsText(label, selected)), tone: '' }]
              : [])
          ],
          confidence: {
            below: confidence.belowThreshold,
            heading: confidence.score ? label('ui.review.score.heading', confidence.score) : label('ui.review.score.none'),
            belowHeading: confidence.score && confidence.belowThreshold
              ? label('ui.review.score.belowHeading', proposal?.threshold)
              : null,
            none: !confidence.score,
            shares: confidence.shares.map(share => ({
              kind: share.kind,
              origin: label(`ui.origin.kind.${share.kind}`),
              text: label('ui.review.score.share', share.values, share.weight),
              contribution: share.contribution
            })),
            weights: label('ui.review.score.weights', proposal?.weights, proposal?.threshold)
          },
          allValues: {
            summary: label('ui.review.values.all', selected.values.length),
            values: selected.values.map(value => ({ path: value.path, text: `${value.path} = ${value.value} (${value.originText})` }))
          }
        }
      : null,
    sources: SOURCES.map(source => label(`ui.review.source.${source}`)),
    delivery: {
      accepted: label('ui.review.accepted', counts.accepted),
      rejected: label('ui.review.rejected', counts.rejected),
      pending: label('ui.review.pending', counts.pending),
      withdrawn: counts.withdrawn ? label('ui.review.withdrawn', counts.withdrawn) : null,
      approved: proposal?.approved ?? false,
      download: api.archiveUrl(proposalId),
      approve: () => void decide(() => api.approve(proposalId)),
      openPreview: () => notify.current.onPreview(),
      pullRequest: {
        text: label('ui.review.pullRequest.open', forgeName(repositories?.[0]?.forge ?? 'github')),
        disabled: !repositories || Boolean(repositoriesRefused) || Boolean(unavailable),
        describedBy: unavailable ? 'pull-request-unavailable' : undefined,
        open: () => notify.current.onPreview()
      },
      unavailable: repositoriesRefused
        ? { alert: true, text: refusalText(labels, repositoriesRefused) }
        : unavailable ? { alert: false, text: label(unavailable) } : null
    }
  };
};
