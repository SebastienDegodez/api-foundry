// The ViewModel of the Preview screen (PRD §19, Prévisualisation avant PR; E1.10): the files that would leave (zone 2)
// with their diff and why each change was made (zone 3), the pull request title and description, which can still be
// rewritten (zone 4), and the checks (zone 5). Opening it produces nothing. Zone 1 opens the pull request (E1.5) onto
// the repository and base branch the person picks among those their team space reaches: disabled while no example is
// accepted, no repository is reached, a check fails (named), or the preview is not read; a refusal is shown next to it
// in the person's language, the link of the pull request opened once it is.
// Every answer is dropped when the screen moved to another proposal in the meantime, and the proposal read last is the
// one shown: a slow answer never overwrites what the person sees now. Every action targets the proposal shown now.
// What the person typed is never lost to a slower answer: a saved description only replaces the text when the text still
// is the one that was sent.
import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import type { DeliveryPreview, OpenedPullRequest, PullRequestText, Repository, ReviewedProposal } from '../../shared/kernel/foundry';
import type { PreviewGateway } from '../application/PreviewGateway';
import { chosenRepository, repositoryOption } from '../../shared/kernel/repository';
import { labelOf, refusalOf, refusalText, techniqueLabel, type Labels, type Refusal } from '../../shared/kernel/labels';
import { forgeName } from '../../shared/application/forge';
import {
  checkLines,
  descriptionEdited,
  failedCheckNames,
  fileStatus,
  isOfDispatchers,
  noAi,
  operationCount,
  proposers
} from '../application/preview';
import { pullRequestUnavailable, tally } from '../../shared/application/review';

export type PreviewViewModelInput = {
  api: PreviewGateway;
  labels: Labels;
  proposalId: string;
  // The repositories the team space reaches: null until asked, and why they could not be read.
  repositories: Repository[] | null;
  repositoriesRefused: Refusal | null;
  onBack: () => void;
  // A proposal was read: how many of its examples wait for a person, which the navigation counts.
  onChanged: (pending: number) => void;
  onRefusal: (refusal: Refusal | null) => void;
};

export type PreviewViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // The preview and the description are read once; a failed first reading shows the screen without them.
  status: 'loading' | 'ready' | 'failed';
  // The API of the proposal, empty until it is read.
  apiName: string;
  back: () => void;
  // The examples archive once approved, else the approval.
  delivery: { kind: 'download'; href: string } | { kind: 'approve'; disabled: boolean; approve: () => void };
  pullRequest: { text: string; disabled: boolean; open: () => void };
  opened: { address: string } | null;
  refused: string | null;
  // Why the pull request is not offered: its repository refused, nothing to open yet, or a failing check.
  banner: { id: string; reason: 'refused' | 'unavailable' | 'blocked'; alert: boolean; text: string } | null;
  // The file of dispatchers the pull request replaces when the repository already holds it, said before it is opened.
  replaces: string | null;
  chips: { proposedBy: string; noAi: boolean };
  target: {
    value: string;
    options: { value: string; text: string }[];
    choose: (option: string) => void;
    base: string;
    setBase: (base: string) => void;
    disabled: boolean;
    branch: string | null;
  } | null;
  files: {
    heading: string;
    rows: { path: string; status: string; statusText: string; added: string; removed: string; pressed: boolean; select: () => void }[];
  };
  diff: { path: string; lines: { key: string; kind: string; text: string }[] };
  changes: { heading: string; rows: { key: string; text: string; severity: string; severityText: string }[] };
  description: { title: string; body: string; setTitle: (title: string) => void; setBody: (body: string) => void; save: () => void; saving: boolean; disabled: boolean };
  checks: {
    key: string;
    outcome: string;
    name: string;
    failing: string[];
    flagging: string[];
    outcomeText: string;
    count: string | null;
  }[];
};

const NO_FILE = { path: '', diff: [] as DeliveryPreview['files'][number]['diff'] };
const SIGN = { added: '+', removed: '-', unchanged: ' ' };

export const usePreviewViewModel = ({
  api, labels, proposalId, repositories, repositoriesRefused, onBack, onChanged, onRefusal
}: PreviewViewModelInput): PreviewViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const notify = useRef({ onBack, onChanged, onRefusal });
  // Written during the commit, before any answer or click can read it.
  useLayoutEffect(() => {
    notify.current = { onBack, onChanged, onRefusal };
  }, [onBack, onChanged, onRefusal]);
  const refuse = (error: unknown) => notify.current.onRefusal(refusalOf(error));

  const [status, setStatus] = useState<'loading' | 'ready' | 'failed'>('loading');
  const [preview, setPreview] = useState<DeliveryPreview | null>(null);
  const [proposal, setProposal] = useState<ReviewedProposal | null>(null);
  const [selectedFile, setSelectedFile] = useState(0);
  const [title, setTitle] = useState('');
  const [body, setBody] = useState('');
  // The title and body Foundry holds, to tell an edit not saved yet.
  const [saved, setSaved] = useState<PullRequestText>({ title: '', body: '' });
  const [target, setTarget] = useState('');
  const [base, setBase] = useState('main');
  const [opened, setOpened] = useState<OpenedPullRequest | null>(null);
  // The refusal as it came, written again whenever the language changes.
  const [refused, setRefused] = useState<Refusal | null>(null);
  const [opening, setOpening] = useState(false);
  const [saving, setSaving] = useState(false);
  const [approving, setApproving] = useState(false);

  // The screen of one proposal: a change of proposal or of API, or the end of the screen, closes it.
  const scope = useRef(0);
  // Each reading of the proposal takes a number: only the latest one shows its answer.
  const reading = useRef(0);
  const busy = useRef({ opening: false, saving: false, approving: false });
  const proposalNow = useRef(proposalId);
  proposalNow.current = proposalId;
  const textNow = useRef<PullRequestText>({ title, body });
  textNow.current = { title, body };
  const savedNow = useRef(saved);
  savedNow.current = saved;

  // What Foundry holds now; the text on screen follows it unless the person typed something else since it was sent.
  const describe = (description: PullRequestText, sent?: PullRequestText) => {
    const held = { title: description.title, body: description.body };
    savedNow.current = held;
    setSaved(held);
    if (!sent || !descriptionEdited(sent, textNow.current)) {
      setTitle(held.title);
      setBody(held.body);
    }
  };

  const applyProposal = useCallback((read: ReviewedProposal) => {
    setProposal(read);
    notify.current.onChanged(tally(read.items).pending);
  }, []);

  // The proposal read again (approval, pull request opened): the one asked for last is the one shown.
  const readProposal = useCallback(async (mine: number): Promise<void> => {
    const turn = ++reading.current;
    try {
      const read = await api.proposal(proposalNow.current);
      if (mine === scope.current && turn === reading.current) {
        applyProposal(read);
      }
    } catch (error) {
      if (mine === scope.current && turn === reading.current) {
        refuse(error);
      }
    }
  }, [api, applyProposal]);

  // A new proposal starts without what was read, typed or opened for the previous one.
  useEffect(() => {
    const mine = ++scope.current;
    reading.current++;
    busy.current = { opening: false, saving: false, approving: false };
    setStatus('loading');
    setPreview(null);
    setProposal(null);
    setSelectedFile(0);
    setTitle('');
    setBody('');
    setSaved({ title: '', body: '' });
    setBase('main');
    setTarget('');
    setOpened(null);
    setRefused(null);
    setOpening(false);
    setSaving(false);
    setApproving(false);
    Promise.all([api.deliveryPreview(proposalId), api.pullRequestDescription(proposalId), api.proposal(proposalId)]).then(
      ([readPreview, description, read]) => {
        if (mine !== scope.current) {
          return;
        }
        setPreview(readPreview);
        describe(description);
        applyProposal(read);
        setStatus('ready');
        notify.current.onRefusal(null);
      },
      (error: unknown) => {
        if (mine === scope.current) {
          setStatus('failed');
          refuse(error);
        }
      }
    );
    return () => {
      if (scope.current === mine) {
        scope.current++;
      }
      reading.current++;
    };
  }, [api, proposalId, applyProposal]);

  const options = (repositories ?? []).map(repository => ({ value: repositoryOption(repository), text: repository.name }));
  // The first repository until the person picks another that the team space still reaches.
  const chosenOption = options.some(option => option.value === target) ? target : (options[0]?.value ?? '');
  const chosen = chosenOption ? chosenRepository(chosenOption) : null;
  const counts = tally(proposal?.items ?? []);
  const failed = preview ? failedCheckNames(label, labels, preview.checks.checks) : [];
  const unavailable = repositories && proposal ? pullRequestUnavailable(counts, repositories) : null;
  const closed =
    status !== 'ready' || !proposal || Boolean(repositoriesRefused) || Boolean(unavailable) || failed.length > 0 || !chosen
    || opening || saving || Boolean(opened);

  async function save() {
    if (busy.current.saving || busy.current.opening) {
      return;
    }
    const mine = scope.current;
    const sent = { ...textNow.current };
    busy.current.saving = true;
    setSaving(true);
    try {
      const description = await api.editPullRequestDescription(proposalNow.current, sent);
      if (mine === scope.current) {
        describe(description, sent);
        notify.current.onRefusal(null);
      }
    } catch (error) {
      if (mine === scope.current) {
        refuse(error);
      }
    } finally {
      if (mine === scope.current) {
        busy.current.saving = false;
        setSaving(false);
      }
    }
  }

  async function openPullRequest() {
    if (closed || !chosen || busy.current.opening || busy.current.saving) {
      return;
    }
    const mine = scope.current;
    const id = proposalNow.current;
    const sent = { ...textNow.current };
    const onto = { forge: chosen.forge, repository: chosen.name, base };
    busy.current.opening = true;
    setOpening(true);
    setRefused(null);
    try {
      if (descriptionEdited(savedNow.current, sent)) {
        const description = await api.editPullRequestDescription(id, sent);
        if (mine !== scope.current) {
          return;
        }
        describe(description, sent);
      }
      const answer = await api.openPullRequest(id, onto);
      if (mine !== scope.current) {
        return;
      }
      setOpened(answer);
      notify.current.onRefusal(null);
      // The pull request approved the proposal and journaled its opening: it is read again.
      await readProposal(mine);
    } catch (error) {
      // Shown next to the button only, not again by the shell.
      if (mine === scope.current) {
        setRefused(refusalOf(error));
        notify.current.onRefusal(null);
      }
    } finally {
      if (mine === scope.current) {
        busy.current.opening = false;
        setOpening(false);
      }
    }
  }

  async function approve() {
    if (!proposal || busy.current.approving) {
      return;
    }
    const mine = scope.current;
    const turn = ++reading.current;
    busy.current.approving = true;
    setApproving(true);
    try {
      const approved = await api.approve(proposalNow.current);
      if (mine === scope.current && turn === reading.current) {
        applyProposal(approved);
        notify.current.onRefusal(null);
      }
    } catch (error) {
      if (mine === scope.current && turn === reading.current) {
        refuse(error);
      }
    } finally {
      if (mine === scope.current) {
        busy.current.approving = false;
        setApproving(false);
      }
    }
  }

  const file = preview?.files[selectedFile] ?? NO_FILE;
  const dispatchers = preview?.files.find(isOfDispatchers);
  const lines = checkLines(label, labels, preview?.checks.checks ?? []);
  const operations = operationCount(preview?.changes ?? []);
  const algorithms = proposers(labels, preview?.changes ?? []);
  const blocker = repositoriesRefused
    ? { id: 'pull-request-unavailable-preview', reason: 'refused' as const, alert: true, text: refusalText(labels, repositoriesRefused) }
    : unavailable
      ? { id: 'pull-request-unavailable-preview', reason: 'unavailable' as const, alert: false, text: label(unavailable) }
      : failed.length
        ? { id: 'pull-request-blocked', reason: 'blocked' as const, alert: false, text: label('ui.preview.blocked', failed.join(' · ')) }
        : null;

  return {
    label,
    status,
    apiName: proposal?.apiName ?? '',
    back: () => notify.current.onBack(),
    delivery: proposal?.approved
      ? { kind: 'download', href: api.archiveUrl(proposalId) }
      : { kind: 'approve', disabled: !proposal || approving, approve: () => void approve() },
    pullRequest: {
      text: label('ui.review.pullRequest.open', forgeName(chosen?.forge ?? 'github')),
      disabled: closed,
      open: () => void openPullRequest()
    },
    opened: opened ? { address: opened.address } : null,
    refused: refused ? refusalText(labels, refused) : null,
    banner: blocker,
    replaces: dispatchers ? label('ui.preview.replaces', dispatchers.path) : null,
    chips: { proposedBy: algorithms.join(' · ') || '—', noAi: noAi(preview?.checks.checks ?? []) },
    target: repositories?.length
      ? {
          value: chosenOption,
          options,
          choose: setTarget,
          base,
          setBase,
          disabled: Boolean(opened),
          branch: opened?.branch ?? null
        }
      : null,
    files: {
      heading: label('ui.preview.files', preview?.files.length ?? 0),
      rows: (preview?.files ?? []).map((candidate, index) => {
        const state = fileStatus(candidate);
        return {
          path: candidate.path,
          status: state,
          statusText: label(`ui.preview.file.${state}`),
          added: `+${candidate.addedLines}`,
          removed: `−${candidate.removedLines}`,
          pressed: index === selectedFile,
          select: () => setSelectedFile(index)
        };
      })
    },
    diff: {
      path: file.path,
      lines: file.diff.map((line, index) => ({ key: `${index}`, kind: line.kind, text: `${SIGN[line.kind]} ${line.text}` }))
    },
    changes: {
      heading: label('ui.preview.why'),
      rows: (preview?.changes ?? []).map((change, index) => {
        const technique = techniqueLabel(labels, change.reason);
        const reason = change.algorithm ? `${technique}, ${change.algorithm}` : technique;
        return {
          key: `${index}`,
          text: label('ui.preview.change', change.operation, change.itemName, reason),
          severity: change.severity.toLowerCase(),
          severityText: `(${label(`ui.preview.severity.${change.severity}`)})`
        };
      })
    },
    description: { title, body, setTitle, setBody, save: () => void save(), saving, disabled: saving || opening },
    checks: lines.map(line => ({
      key: line.check,
      outcome: line.outcome,
      name: line.name,
      failing: line.failing,
      flagging: line.flagging,
      outcomeText: label(`ui.preview.outcome.${line.outcome}`),
      count: line.check === 'operation-keys' && line.outcome === 'passed' ? ` · ${label('ui.preview.ofCount', operations, operations)}` : null
    }))
  };
};
