// The ViewModel of the Audit screen (PRD §19, Audit des contrats; E1.9, E1.19), zone by zone: the header with the last
// audit, the ruleset it ran (before any audit, the one the team chose), the rules it disabled (E1.18) and « Run audit »;
// the types of findings, which filter everything below; the contracts audited in Microcks and in git with what the filter
// leaves of them; and the contract selected, its findings under their type, its SARIF report and « Fix », the corrected
// version of that contract as a minimal patch (E1.9, E1.15), previewed before its pull request. Every figure and every
// type comes from the HTTP resources.
//
// The list and the contract stand side by side; on a narrow screen one replaces the other, and the focus follows.
//
// Every answer is dropped when it is no longer the one the screen waits for: a contract read late is dropped when another
// was chosen since (the findings and their correction go together), and every answer ends with the screen. The audit a
// person runs is the one answer never dropped by something else: while it runs the contracts cannot be opened, and the
// correction cannot be previewed; the preview opens on the correction the screen shows, as it was read.
import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import type { AuditOverview, AuditSummary, ContractAudit, CorrectionPreview, TypeTally } from '../../shared/kernel/foundry';
import type { AuditGateway } from '../application/AuditGateway';
import {
  contractsOf, disabledText, filterKept, fixText, groupsOf, isAuditedTwice, lastAudit, latestAudit, levels, messageParts, ruleText,
  shownText, sourceFile, sourceText, tallyOf, typeChoices, typeName, typesText, where, type LevelCount, type MessagePart, type TypeFilter
} from '../application/audit';
import { useFocus, type FocusNode } from '../../shared/useFocus/useFocus';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../shared/kernel/labels';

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
  // Where it was read, when its name and version alone leave a doubt.
  source: string | null;
  levels: LevelCount[];
  types: string;
  open: () => void;
};

export type FindingRow = {
  key: string;
  message: (MessagePart & { key: string })[];
  where: { text: string; code: boolean };
  level: { kind: string; text: string };
  why: string;
  // Each place, when there are several.
  places: { key: string; site: string }[];
  rule: string;
};

export type FindingGroupView = { key: string; title: string; count: number; findings: FindingRow[] };

export type AuditedContractView = {
  key: string;
  title: string;
  origin: string;
  levels: LevelCount[];
  groups: FindingGroupView[];
  // What is said when there is no finding.
  clean: string | null;
  sarif: string;
  fix: { text: string; disabled: boolean; open: () => void } | null;
  uncorrectable: string | null;
};

export type AuditViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // The audits are read once; a failed first reading shows the screen without them.
  status: 'loading' | 'ready' | 'failed';
  lastAudit: string | null;
  ruleset: string;
  disabled: string | null;
  run: { text: string; disabled: boolean; run: () => void };
  unreached: { key: string; text: string }[];
  unreadable: string | null;
  // The contract the screen was opened for, when the audit does not have it: none is then chosen in its place.
  missing: string | null;
  types: { key: string; text: string; chosen: boolean; choose: () => void }[];
  // What the filter leaves, announced each time it changes.
  shown: string;
  contracts: ContractRow[];
  contract: AuditedContractView | null;
  // On a narrow screen, whether the contract replaces the list.
  reading: boolean;
  backToList: () => void;
  nodeOf: (...keys: string[]) => FocusNode;
  // The correction being previewed, which replaces the screen.
  correcting: CorrectionPreview | null;
  closeCorrection: () => void;
};

export const TITLE = 'title';
export const FIX = 'fix';

// The findings of a contract the filter leaves, each group under the name of its type.
function groupViews(label: Label, labels: Labels, audit: ContractAudit, types: TypeTally[], type: TypeFilter): FindingGroupView[] {
  return groupsOf(audit.findings.map((finding, index) => ({ ...finding, key: `${index}` })), types, type).map(group => ({
    key: group.type,
    title: typeName(label, group.type),
    count: group.findings.length,
    findings: group.findings.map(finding => ({
      key: finding.key,
      message: messageParts(labels, finding).map((part, at) => ({ ...part, key: `${at}` })),
      where: where(label, finding),
      level: { kind: finding.level, text: label(`ui.audit.level.${finding.level}`) },
      why: label(`ui.audit.why.${finding.rule}`),
      places: finding.places.length > 1 ? finding.places.map((place, at) => ({ key: `${at}`, site: place.site })) : [],
      rule: ruleText(label, finding)
    }))
  }));
}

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
  const [wantedType, setWantedType] = useState<TypeFilter>(null);
  const [reading, setReading] = useState(Boolean(opening));
  const { nodeOf, focusOn } = useFocus();

  // The screen of one API: a change of API, or the end of the screen, closes it.
  const scope = useRef(0);
  // Each contract asked for takes a number: only the latest one shows its findings and its correction.
  const showing = useRef(0);
  const busy = useRef(false);
  const selectedNow = useRef(selected);
  const typeNow = useRef(wantedType);
  useLayoutEffect(() => {
    selectedNow.current = selected;
    typeNow.current = wantedType;
  }, [selected, wantedType]);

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

  // The contracts audited: the one selected stays when the filter still shows it, else the one the screen was opened for, none
  // when the audit does not have it; else the first the filter shows.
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
    const listing = contractsOf(answer.contracts, filterKept(answer.types, typeNow.current));
    const kept = listing.find(contract => contract.key === selectedNow.current)
      ?? (wanted ? answer.contracts.find(contract => contract.apiName === wanted.name && contract.apiVersion === wanted.version) : listing[0]);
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
    setWantedType(null);
    setReading(Boolean(openingNow.current));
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

  function open(key: string) {
    if (busy.current) {
      return;
    }
    show(key, scope.current).then(
      shown => {
        if (shown) {
          setReading(true);
          focusOn(TITLE);
          notify.current.onRefusal(null);
        }
      },
      refuse
    );
  }

  // The filter; the contract selected gives way to the first one shown when it has no finding of the type.
  function choose(wanted: TypeFilter) {
    setWantedType(wanted);
    const listing = contractsOf(overview?.contracts ?? [], wanted);
    if (busy.current || listing.some(contract => contract.key === selected)) {
      return;
    }
    show(listing[0]?.key ?? null, scope.current).then(shown => shown && notify.current.onRefusal(null), refuse);
  }

  const contracts = overview?.contracts ?? [];
  const types = overview?.types ?? [];
  const type = filterKept(types, wantedType);
  const listing = contractsOf(contracts, type);
  const ruleset = overview?.ruleset || chosen || '—';
  const summary = contracts.find(contract => contract.key === selected);
  const nameOf = (contract: Pick<AuditSummary, 'apiName' | 'apiVersion'>) => `${contract.apiName} ${contract.apiVersion}`;

  function contractView(shown: ContractAudit, audited: AuditSummary): AuditedContractView {
    const file = sourceFile(audited);
    const fix = fixText(label, correction);
    return {
      key: shown.key,
      title: nameOf(shown),
      origin: [sourceText(label, audited), ...(file && audited.role ? [file] : []), label('ui.audit.lastAudit', lastAudit(label, audited.auditedAt))].join(' · '),
      levels: levels(label, audited),
      groups: groupViews(label, labels, shown, types, type),
      clean: shown.findings.length === 0 ? label('ui.audit.clean', audited.ruleset) : null,
      sarif: api.sarifUrl(shown.key),
      fix: fix === null
        ? null
        : {
            text: fix,
            disabled: switching || running,
            open: () => {
              if (!switching && !busy.current) {
                setPreviewing(correction);
              }
            }
          },
      uncorrectable: uncorrectable && shown.findings.length > 0 ? refusalText(labels, uncorrectable) : null
    };
  }

  return {
    label,
    status,
    lastAudit: latestAudit(label, contracts),
    ruleset: label('ui.audit.ruleset', ruleset),
    disabled: disabledText(label, overview),
    run: {
      text: running ? label('ui.audit.running') : label('ui.audit.run'),
      disabled: running || status === 'loading',
      run: () => void run()
    },
    unreached: (overview?.unreached ?? []).map(source => ({ key: source, text: label(`ui.audit.unreached.${source}`) })),
    unreadable: overview?.unreadable.length ? label('ui.audit.unreadable', overview.unreadable.join(', ')) : null,
    missing: opening && overview && selected === null && !switching ? label('ui.audit.notAudited', opening.name, opening.version) : null,
    types: types.length === 0 ? [] : typeChoices(label, types).map(choice => ({
      key: choice.type ?? 'all', text: choice.text, chosen: choice.type === type, choose: () => choose(choice.type)
    })),
    shown: contracts.length === 0 ? '' : shownText(label, listing, type),
    contracts: listing.map(contract => ({
      key: contract.key,
      selected: contract.key === selected,
      api: nameOf(contract),
      source: isAuditedTwice(contracts, contract) ? sourceText(label, contract) : null,
      levels: levels(label, tallyOf(contract, type)),
      types: typesText(label, contract, type),
      open: () => open(contract.key)
    })),
    contract: audit && summary ? contractView(audit, summary) : null,
    reading: reading && audit !== null && summary !== undefined,
    backToList: () => {
      setReading(false);
      focusOn(...(selected === null ? [] : [selected]));
    },
    nodeOf,
    correcting: previewing,
    closeCorrection: () => {
      setPreviewing(null);
      focusOn(FIX, TITLE);
    }
  };
};
