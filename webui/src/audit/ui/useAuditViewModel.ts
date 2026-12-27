// The ViewModel of the Audit screen (PRD §19, Audit des contrats; E1.9, E1.19), zone by zone: the header with the ruleset
// the last audit ran (before any audit, the one the team chose), how many rules it disabled (E1.18) and « Run audit » (1),
// the contracts audited in Microcks and in git with their errors and warnings (2), the findings of the contract selected,
// each explained with its rule and version, and its SARIF report (3), and « Fix it » (4): the corrected version of that
// contract as a minimal patch (E1.9, E1.15), previewed before its pull request. Every figure comes from the HTTP resources.
//
// Every answer is dropped when it is no longer the one the screen waits for: a contract read late is dropped when another
// was chosen since (the findings and their correction go together), and every answer ends with the screen. The audit a
// person runs is the one answer never dropped by something else: while it runs the contracts cannot be opened, and the
// correction cannot be previewed; the preview opens on the correction the screen shows, as it was read.
import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import type { AuditOverview, ContractAudit, CorrectionPreview } from '../../shared/kernel/foundry';
import type { AuditGateway } from '../application/AuditGateway';
import {
  disabledText, explanation, lastAudit, messageParts, sourceFile, sourceText, tally, where, type MessagePart
} from '../application/audit';
import { fixSummary } from '../application/audit';
import { labelOf, refusalOf, refusalText, type Labels, type Refusal } from '../../shared/kernel/labels';

export type AuditViewModelInput = {
  api: AuditGateway;
  labels: Labels;
  // The contract another screen leads here for; the first one otherwise.
  opening?: { name: string; version: string } | null | undefined;
  // The audits as the screen last read them: the figure of the Audit entry of the navigation.
  onAudited: (overview: AuditOverview) => void;
  onRefusal: (refusal: Refusal | null) => void;
};

export type ContractRow = {
  key: string;
  selected: boolean;
  api: string;
  source: { text: string; title: string | undefined };
  errors: { kind: string; text: string };
  warnings: { kind: string; text: string };
  when: string;
  action:
    | { selected: true; text: string }
    | { selected: false; text: string; href: string; ariaLabel: string; open: (event: { preventDefault: () => void }) => void };
};

export type AuditViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // The audits are read once; a failed first reading shows the screen without them.
  status: 'loading' | 'ready' | 'failed';
  ruleset: string;
  disabled: { text: string; title: string } | null;
  run: { text: string; disabled: boolean; run: () => void };
  unreached: { key: string; text: string }[];
  unreadable: string | null;
  // The contract the screen was opened for, when the audit does not have it: none is then chosen in its place.
  missing: string | null;
  contracts: ContractRow[];
  findings: {
    title: string;
    sarif: string;
    alone: boolean;
    clean: string;
    rows: {
      key: string;
      message: (MessagePart & { key: string })[];
      why: string;
      where: { text: string; code: boolean };
      level: { kind: string; text: string };
    }[];
  } | null;
  fix: { summary: string; preview: { disabled: boolean; open: () => void }; nothing: boolean; uncorrectable: string | null } | null;
  // The correction being previewed, which replaces the screen.
  correcting: CorrectionPreview | null;
  closeCorrection: () => void;
};

export const useAuditViewModel = ({ api, labels, opening, onAudited, onRefusal }: AuditViewModelInput): AuditViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const notify = useRef({ onAudited, onRefusal });
  useLayoutEffect(() => {
    notify.current = { onAudited, onRefusal };
  }, [onAudited, onRefusal]);
  const openingNow = useRef(opening);
  const refuse = (error: unknown) => notify.current.onRefusal(refusalOf(error));

  const [status, setStatus] = useState<'loading' | 'ready' | 'failed'>('loading');
  const [overview, setOverview] = useState<AuditOverview | null>(null);
  const [selected, setSelected] = useState<string | null>(null);
  const [audit, setAudit] = useState<ContractAudit | null>(null);
  const [running, setRunning] = useState(false);
  // The ruleset the team chose, shown before any audit.
  const [chosen, setChosen] = useState<string | null>(null);
  const [correction, setCorrection] = useState<CorrectionPreview | null>(null);
  const [uncorrectable, setUncorrectable] = useState<Refusal | null>(null);
  // A contract is being read: the correction shown is the previous one's.
  const [switching, setSwitching] = useState(false);
  const [previewing, setPreviewing] = useState<CorrectionPreview | null>(null);

  // The screen of one API: a change of API, or the end of the screen, closes it.
  const scope = useRef(0);
  // Each contract asked for takes a number: only the latest one shows its findings and its correction.
  const showing = useRef(0);
  const busy = useRef(false);
  const selectedNow = useRef(selected);
  useLayoutEffect(() => {
    selectedNow.current = selected;
  }, [selected]);

  // The findings of a contract, then its correction beside them. Resolves with false when something newer took the place
  // of this answer (nothing is shown), and rejects only when the answer is still the one waited for.
  const show = useCallback(async (key: string | null, mine: number): Promise<boolean> => {
    const turn = ++showing.current;
    const current = () => mine === scope.current && turn === showing.current;
    if (key === null) {
      setSelected(null);
      setAudit(null);
      setCorrection(null);
      setUncorrectable(null);
      setSwitching(false);
      return true;
    }
    setSwitching(true);
    let found: ContractAudit;
    try {
      found = await api.contractAudit(key);
    } catch (error) {
      if (!current()) {
        return false;
      }
      setSwitching(false);
      throw error;
    }
    if (!current()) {
      return false;
    }
    setSelected(key);
    setAudit(found);
    setCorrection(null);
    setUncorrectable(null);
    setSwitching(false);
    api.contractCorrection(key).then(
      answer => current() && setCorrection(answer),
      (error: unknown) => current() && setUncorrectable(refusalOf(error))
    );
    return true;
  }, [api]);

  // The contracts audited: the one selected stays when the audit still has it, else the one the screen was opened for, none when
  // the audit does not have it; else the first.
  const listed = useCallback(async (answer: AuditOverview, mine: number): Promise<void> => {
    setOverview(answer);
    setStatus('ready');
    if (!answer.ruleset) {
      api.auditRules().then(
        rules => mine === scope.current && setChosen(rules.ruleset),
        () => mine === scope.current && setChosen(null)
      );
    }
    notify.current.onAudited(answer);
    const wanted = openingNow.current;
    const kept = answer.contracts.find(contract => contract.key === selectedNow.current)
      ?? (wanted ? answer.contracts.find(contract => contract.apiName === wanted.name && contract.apiVersion === wanted.version) : answer.contracts[0]);
    try {
      await show(kept?.key ?? null, mine);
    } catch (error) {
      // Findings that cannot be read are not shown for a contract that may be gone.
      setSelected(null);
      setAudit(null);
      setCorrection(null);
      setUncorrectable(null);
      throw error;
    }
  }, [api, show]);

  useEffect(() => {
    const mine = ++scope.current;
    showing.current++;
    busy.current = false;
    setStatus('loading');
    setOverview(null);
    setSelected(null);
    setAudit(null);
    setRunning(false);
    setChosen(null);
    setCorrection(null);
    setUncorrectable(null);
    setSwitching(false);
    setPreviewing(null);
    api.auditOverview().then(
      answer => {
        if (mine === scope.current) {
          listed(answer, mine).catch(refuse);
        }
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
      showing.current++;
    };
  }, [api, listed]);

  async function run() {
    if (busy.current || status === 'loading') {
      return;
    }
    const mine = scope.current;
    busy.current = true;
    setRunning(true);
    try {
      const answer = await api.runAudit();
      if (mine !== scope.current) {
        return;
      }
      await listed(answer, mine);
      notify.current.onRefusal(null);
    } catch (error) {
      if (mine === scope.current) {
        refuse(error);
      }
    } finally {
      if (mine === scope.current) {
        busy.current = false;
        setRunning(false);
      }
    }
  }

  function open(key: string, event: { preventDefault: () => void }) {
    event.preventDefault();
    if (busy.current) {
      return;
    }
    const mine = scope.current;
    show(key, mine).then(
      shown => shown && notify.current.onRefusal(null),
      refuse
    );
  }

  const ruleset = overview?.ruleset || chosen || '—';
  const selectedRuleset = overview?.contracts.find(contract => contract.key === selected)?.ruleset ?? ruleset;
  const disabled = disabledText(label, overview);
  const rows = (overview?.contracts ?? []).map((contract): ContractRow => {
    const errors = tally(contract.errors, 'error');
    const warnings = tally(contract.warnings, 'warning');
    const name = `${contract.apiName} ${contract.apiVersion}`;
    const file = sourceFile(contract);
    return {
      key: contract.key,
      selected: contract.key === selected,
      api: name,
      source: { text: sourceText(label, contract), title: file ? label('ui.audit.sourceFile', file) : undefined },
      errors: { kind: errors.kind, text: `${errors.mark} ${errors.count}` },
      warnings: { kind: warnings.kind, text: `${warnings.mark} ${warnings.count}` },
      when: lastAudit(label, contract.auditedAt),
      action:
        contract.key === selected
          ? { selected: true, text: label('ui.audit.selected') }
          : {
              selected: false,
              text: label('ui.audit.open'),
              href: `#${encodeURIComponent(contract.key)}`,
              ariaLabel: label('ui.audit.openContract', name, sourceText(label, contract)),
              open: event => open(contract.key, event)
            }
    };
  });

  return {
    label,
    status,
    ruleset: label('ui.audit.ruleset', ruleset),
    disabled: disabled && overview ? { text: disabled, title: label('ui.audit.disabledList', overview.disabledRules.join(', ')) } : null,
    run: {
      text: running ? label('ui.audit.running') : label('ui.audit.run'),
      disabled: running || status === 'loading',
      run: () => void run()
    },
    unreached: (overview?.unreached ?? []).map(source => ({ key: source, text: label(`ui.audit.unreached.${source}`) })),
    unreadable: overview?.unreadable.length ? label('ui.audit.unreadable', overview.unreadable.join(', ')) : null,
    missing: opening && overview && selected === null && !switching ? label('ui.audit.notAudited', opening.name, opening.version) : null,
    contracts: rows,
    findings: audit
      ? {
          title: label('ui.audit.findings', `${audit.apiName} ${audit.apiVersion}`),
          sarif: api.sarifUrl(audit.key),
          alone: audit.findings.length === 0,
          clean: label('ui.audit.clean', selectedRuleset),
          rows: audit.findings.map((finding, index) => ({
            key: `${index}`,
            message: messageParts(labels, finding).map((part, at) => ({ ...part, key: `${at}` })),
            why: explanation(label, finding),
            where: where(label, finding),
            level: { kind: finding.level, text: `${finding.level === 'error' ? '✕' : '!'} ${label(`ui.audit.level.${finding.level}`)}` }
          }))
        }
      : null,
    fix: audit?.findings.length
      ? {
          summary: fixSummary(label, correction),
          preview: {
            disabled: !correction || correction.corrected === 0 || switching || running,
            open: () => {
              if (correction && correction.corrected > 0 && !switching && !busy.current) {
                setPreviewing(correction);
              }
            }
          },
          nothing: correction?.corrected === 0,
          uncorrectable: uncorrectable ? refusalText(labels, uncorrectable) : null
        }
      : null,
    correcting: previewing,
    closeCorrection: () => setPreviewing(null)
  };
};
