// The ViewModel of the preview of a contract correction before its pull request (PRD §19, Prévisualisation avant PR, zones
// 1 to 4; E1.9, E1.15): the header with Back, the download of the corrected contract and « Open PR » (1), the one file (2),
// its diff cut into hunks and why each change (3), the pull request title and description (4). The compatibility of the
// corrected contract by diff.classifier v1 (E1.14) is next to the file (2) and under the diff (3): a breaking change is an
// alert, a risky one a warning, each with the suggested version. The pull request opens only on the repository the
// contract was read from, its primary source (E2.4); a contract read in Microcks is downloaded instead. The checks of
// E1.10 sit next to the pull request (zone 5), and the field-level differences open on a page of their own.
//
// The screen shows the preview it was given for as long as it lives: whoever shows another correction mounts it again.
// Opening the pull request creates something remote: while it runs Back and the differences are disabled, and its answer
// (the link of the pull request, or the refusal) is always shown, never dropped by something the person does next.
import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import type { CorrectionPreview, OpenedPullRequest } from '../../shared/kernel/foundry';
import type { FoundryApi } from '../../shared/infrastructure/FoundryApi';
import { correctedFileName, compatibilityChange, correctionChecks, hunks, proposedBy, reason, suggestedVersion, verdictMark } from '../../shared/application/correction';
import { diffKind, diffLine } from '../../shared/application/context';
import { labelOf, refusalOf, refusalText, type Labels, type Refusal } from '../../shared/application/labels';
import { forgeName } from '../../shared/application/overview';

export type AuditCorrectionViewModelInput = {
  api: FoundryApi;
  labels: Labels;
  preview: CorrectionPreview;
  onBack: () => void;
  // The screen the preview came from, named in its crumb; the Audit screen by default (a contract updated to its traffic
  // names its own).
  crumb?: string | null;
  // Opens the pull request of this preview; by default the one of the correction onto the primary source of its contract,
  // holding the patch the preview showed.
  openPullRequest?: (preview: CorrectionPreview) => Promise<OpenedPullRequest>;
  // Saves the corrected contract under its own file name.
  saveFile: (text: string, name: string, type: string) => void;
};

export type AuditCorrectionViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // The field-level differences replace the preview while they are open.
  differences: boolean;
  showDifferences: () => void;
  closeDifferences: () => void;
  crumb: string;
  back: () => void;
  // Back and the differences stay out of reach while the pull request opens.
  leaving: { disabled: boolean };
  download: () => void;
  deliverable: boolean;
  pullRequest: { text: string; disabled: boolean; open: () => void } | null;
  opened: { address: string } | null;
  refused: string | null;
  chips: { proposedBy: string; target: { repository: string; base: string; branch: string | null } | null };
  alert: { tone: 'breaking' | 'risky'; role: 'alert' | 'status'; strong: string; text: string } | null;
  notDeliverable: string | null;
  file: { path: string; added: string; removed: string; verdict: string; verdictText: string; differencesLink: boolean };
  diff: { path: string; hunks: { key: string; header: string; lines: { key: string; kind: string; text: string }[] }[] };
  reasons: { key: string; left: boolean; message: string; where: string; outcome: string }[];
  compatibility: {
    algorithm: string;
    verdict: string;
    text: string;
    changes: { key: string; verdict: string; message: string; where: string; outcome: string }[];
    none: boolean;
  };
  text: { title: string; body: string };
  checks: { check: string; outcome: string; name: string; findings: string[]; outcomeText: string }[];
};

export const useAuditCorrectionViewModel = ({
  api, labels, preview, onBack, crumb = null, openPullRequest, saveFile
}: AuditCorrectionViewModelInput): AuditCorrectionViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const notify = useRef({ onBack, openPullRequest, saveFile, api });
  useLayoutEffect(() => {
    notify.current = { onBack, openPullRequest, saveFile, api };
  }, [onBack, openPullRequest, saveFile, api]);
  const [view, setView] = useState<'changes' | 'differences'>('changes');
  const [opened, setOpened] = useState<OpenedPullRequest | null>(null);
  // The refusal as it came, written again whenever the language changes.
  const [refused, setRefused] = useState<Refusal | null>(null);
  const [opening, setOpening] = useState(false);
  const alive = useRef(true);
  const busy = useRef(false);
  useEffect(() => {
    alive.current = true;
    return () => {
      alive.current = false;
    };
  }, []);

  async function open() {
    if (busy.current || opened || !preview.deliverable || !preview.checks.deliverable) {
      return;
    }
    busy.current = true;
    setOpening(true);
    setRefused(null);
    try {
      const ask = notify.current.openPullRequest ?? (shown => notify.current.api.openContractCorrection(shown.contract, shown.digest));
      const answer = await ask(preview);
      if (alive.current) {
        setOpened(answer);
      }
    } catch (error) {
      if (alive.current) {
        setRefused(refusalOf(error));
      }
    } finally {
      busy.current = false;
      if (alive.current) {
        setOpening(false);
      }
    }
  }

  const { compatibility } = preview;
  const version = suggestedVersion(label, compatibility);
  const verdictText = label(`ui.compatibility.verdict.${compatibility.compatibility}`);
  const verdictLine = `${verdictText} · ${version}`;
  const changes = compatibility.changes.map(change => compatibilityChange(label, change));
  const alert = (() => {
    switch (compatibility.compatibility) {
      case 'breaking':
        return { tone: 'breaking' as const, role: 'alert' as const, strong: `✕ ${verdictLine}`, text: label('ui.compatibility.alert.breaking') };
      case 'unavailable':
        return { tone: 'risky' as const, role: 'status' as const, strong: `! ${verdictText}`, text: version };
      case 'risky':
        return { tone: 'risky' as const, role: 'status' as const, strong: `! ${verdictLine}`, text: label('ui.compatibility.alert.risky') };
      default:
        return null;
    }
  })();

  return {
    label,
    differences: view === 'differences',
    showDifferences: () => {
      if (!busy.current) {
        setView('differences');
      }
    },
    closeDifferences: () => setView('changes'),
    crumb: crumb ?? label('ui.tab.audit'),
    back: () => {
      if (!busy.current) {
        notify.current.onBack();
      }
    },
    leaving: { disabled: opening },
    download: () => notify.current.saveFile(preview.revised, correctedFileName(preview.path), 'application/yaml'),
    deliverable: preview.deliverable,
    pullRequest: preview.deliverable
      ? {
          text: label('ui.correction.open', preview.target.forge ? forgeName(preview.target.forge) : ''),
          disabled: opening || Boolean(opened) || !preview.checks.deliverable,
          open: () => void open()
        }
      : null,
    opened: opened ? { address: opened.address } : null,
    refused: refused ? refusalText(labels, refused) : null,
    chips: {
      proposedBy: proposedBy(preview) || '—',
      target: preview.target.repository
        ? { repository: preview.target.repository, base: preview.target.base, branch: preview.branch || null }
        : null
    },
    alert,
    notDeliverable: preview.deliverable ? null : label(preview.source === 'microcks' ? 'ui.correction.microcksOnly' : 'ui.correction.notDeliverable'),
    file: {
      path: preview.path,
      added: `+${preview.addedLines}`,
      removed: `−${preview.removedLines}`,
      verdict: compatibility.compatibility,
      verdictText: verdictLine,
      differencesLink: changes.length > 0
    },
    diff: {
      path: preview.path,
      hunks: hunks(preview.diff).map((hunk, at) => ({
        key: `${at}`,
        header: hunk.header,
        lines: hunk.lines.map((line, index) => ({ key: `${index}`, kind: diffKind(line), text: diffLine(line) }))
      }))
    },
    reasons: preview.corrections.map((correction, index) => {
      const why = reason(label, labels, correction);
      return {
        key: `${index}`,
        left: !why.corrected,
        message: why.message,
        where: `· ${why.place}${why.line > 0 ? ` · ${label('ui.correction.line', why.line)}` : ''}`,
        outcome: `${why.corrected ? '✓' : '!'} ${why.outcome}`
      };
    }),
    compatibility: {
      algorithm: compatibility.algorithm,
      verdict: compatibility.compatibility,
      text: verdictLine,
      changes: changes.map((change, index) => ({
        key: `${index}`,
        verdict: change.verdict,
        message: change.text,
        where: `· ${change.where}`,
        outcome: `${verdictMark(change.verdict)} ${change.label}`
      })),
      none: changes.length === 0 && compatibility.compatibility !== 'unavailable'
    },
    text: { title: preview.title, body: preview.body },
    checks: correctionChecks(label, preview.checks).map(check => ({
      check: check.check,
      outcome: check.outcome,
      name: check.name,
      findings: check.findings,
      outcomeText: `${check.mark} ${check.result}`
    }))
  };
};
