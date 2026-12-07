// The ViewModel of the Context screen (PRD §19, Contexte; E5.3): the algorithms of the catalogue and the audit rules of
// the team with their levels (read only), the dictionaries of the team (E5.3), its memory (E4.2) and the values seen in
// its traffic (E4.7), its skills and agents with the files refused (E4.1), the AI engines of the space (E4.5) and its
// confidence threshold. An edit is never written by Foundry: it is previewed as the pull request it would open, then
// opened by the person onto a repository their team space allows. Foundry refuses an edit a generation could not
// read; the screen shows its refusal next to what was refused and in the shell.
// Every answer is dropped when it is no longer the one asked for last: each zone has its own counter (a read answered
// after a discard of the same list), the previewed change has one (a preview answered after the person left it, a
// pull request opened for a preview that is gone), and the end of the screen closes them all. Every action targets
// what the screen shows now: the dictionary and text previewed, the repository and base branch picked at the click.
import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import type {
  AiEngines,
  Algorithms,
  AuditRules,
  DictionaryProposals,
  LearnedValue,
  ObservedValue,
  OpenedPullRequest,
  TeamFolder,
  TeamFolderChange,
  TeamFolderEdit,
  TeamMemory,
  TeamSkills
} from '../../shared/kernel/foundry';
import type { ContextGateway } from '../application/ContextGateway';
import {
  aiEngineRows,
  algorithmDescription,
  algorithmKey,
  algorithmState,
  type AlgorithmState,
  algorithmVersion,
  editorFlags,
  flagMessages,
  ignoredSwitch,
  memoryKey,
  ruleTitle,
  seenTimes,
  settingMark,
  skillCommit,
  skillKey,
  skillOrigin,
  skillRefusal,
  thresholdText,
  trafficValueKey,
  usesAi,
  valueCount
} from '../../shared/application/context';
import { diffKind, diffLine } from '../../shared/kernel/diff';
import { chosenRepository, repositoryOption } from '../../shared/kernel/repository';
import { labelOf, refusalOf, refusalText, type Labels, type Refusal } from '../../shared/kernel/labels';
import { engineName } from '../../shared/application/engine';
import { forgeName } from '../../shared/application/forge';

export type ContextViewModelInput = {
  api: ContextGateway;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // The link to the Administration screen: it never changes the address, and does nothing without this callback.
  onAdministration?: (() => void) | undefined;
};

// What a refusal is shown next to: the editor of a dictionary, the threshold, the memory zone or the pull request.
type Where = 'dictionary' | 'threshold' | 'memory' | 'open';
type Made = 'dictionary' | 'threshold' | 'memory';

type Action = () => void;

const noQuestionAsked = () => ({ folder: 0, rules: 0, algorithms: 0, engines: 0, memory: 0, traffic: 0, skills: 0 });

export type ContextViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  algorithms: {
    rows: {
      key: string;
      algorithm: string;
      description: string;
      version: string;
      checked: boolean;
      ariaLabel: string;
      state: AlgorithmState;
      stateText: string;
    }[];
    warnings: { key: string; text: string }[];
  } | null;
  rules: {
    ruleset: string;
    rows: { key: string; setting: string; rule: string; title: string; version: string; mark: string; levelText: string }[];
  } | null;
  // The three columns, once the team folder is read.
  zones: {
    dictionaries: {
      rows: { name: string; field: string; values: string; selected: boolean; pressed: boolean; ariaLabel: string; edit: Action }[];
      editor: {
        heading: string;
        text: string;
        setText: (text: string) => void;
        preview: Action;
        disabled: boolean;
        cancel: Action;
        refused: string | null;
        flags: string[];
      } | null;
    };
    memory: {
      learned: {
        rows: { key: string; field: string; value: string; seen: string; promoteLabel: string; discardLabel: string; promote: Action; discard: Action }[];
        none: string;
        promoted: string | null;
      } | null;
      traffic: {
        rows: {
          key: string;
          field: string;
          value: string;
          seen: string;
          dictionary: string;
          promoteLabel: string;
          discardLabel: string;
          promote: Action;
          discard: Action;
        }[];
        none: string;
      } | null;
      note: string | null;
      refused: string | null;
    };
    skills: {
      noAi: boolean;
      list: {
        rows: { key: string; name: string; agent: boolean; origin: string; commit: string | null; commitTitle: string; description: string }[];
        refused: { key: string; origin: string; file: string; reason: string }[];
      } | null;
    };
    ai: {
      administration: { href: string; open: (event: { preventDefault: () => void }) => void };
      engines: { rows: { key: string; used: boolean; name: string; model: string | null; useText: string; noneHint: boolean }[] } | null;
      threshold: {
        value: string;
        setValue: (value: string) => void;
        output: string;
        invalid: string | null;
        preview: Action;
        disabled: boolean;
        refused: string | null;
      };
    };
  } | null;
  // The pull request the change would open, once previewed.
  change: {
    chips: { target: string | null; base: string; branch: string };
    file: { path: string; added: string; removed: string };
    diff: { path: string; lines: { key: string; kind: string; text: string }[] };
    pullRequest: {
      title: string;
      body: string;
      bodyRows: number;
      flags: string[];
      target: {
        value: string;
        options: { value: string; text: string }[];
        choose: (option: string) => void;
        base: string;
        setBase: (base: string) => void;
        open: Action;
        openText: string;
        disabled: boolean;
      } | null;
      refused: string | null;
      opened: { address: string } | null;
    };
  } | null;
};

export const useContextViewModel = ({ api, labels, onRefusal, onAdministration }: ContextViewModelInput): ContextViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const notify = useRef({ onRefusal, onAdministration });
  useLayoutEffect(() => {
    notify.current = { onRefusal, onAdministration };
  }, [onRefusal, onAdministration]);

  const [folder, setFolder] = useState<TeamFolder | null>(null);
  const [editing, setEditing] = useState<string | null>(null);
  const [text, setText] = useState('');
  const [threshold, setThreshold] = useState('0.80');
  const [change, setChange] = useState<TeamFolderEdit | null>(null);
  const [preview, setPreview] = useState<TeamFolderChange | null>(null);
  // What the preview was made from, like where a refusal is shown: the editor shows the flags of its own preview only.
  const [previewFrom, setPreviewFrom] = useState<Made | null>(null);
  const [target, setTarget] = useState('');
  const [base, setBase] = useState('main');
  const [opened, setOpened] = useState<OpenedPullRequest | null>(null);
  const [opening, setOpening] = useState(false);
  // The refusal as it came, written again whenever the language changes.
  const [refused, setRefused] = useState<{ where: Where; refusal: Refusal } | null>(null);
  const [rules, setRules] = useState<AuditRules | null>(null);
  const [algorithms, setAlgorithms] = useState<Algorithms | null>(null);
  const [aiEngines, setAiEngines] = useState<AiEngines | null>(null);
  const [memory, setMemory] = useState<TeamMemory | null>(null);
  const [memoryNote, setMemoryNote] = useState<{ field: string; value: string } | null>(null);
  const [trafficValues, setTrafficValues] = useState<DictionaryProposals | null>(null);
  const [skills, setSkills] = useState<TeamSkills | null>(null);

  // The screen of one API: a new API, or the end of the screen, closes it.
  const scope = useRef(0);
  // Each zone has its own counter: only the latest question about it shows its answer.
  const asking = useRef(noQuestionAsked());
  // The previewed change has one too: leaving it (another edit, a cancel, a new preview) drops what was asked for it.
  const changing = useRef(0);
  const busy = useRef(false);
  // What is being previewed, from the moment it is asked until it is left: its answer may not have come yet.
  const previewing = useRef<Made | null>(null);
  // What the screen shows now, read when the person acts.
  const now = useRef({ editing, text, threshold, change, previewFrom, target, base, opened, folder });
  useLayoutEffect(() => {
    now.current = { editing, text, threshold, change, previewFrom, target, base, opened, folder };
  }, [editing, text, threshold, change, previewFrom, target, base, opened, folder]);

  const refuse = (where: Where, error: unknown) => {
    const refusal = refusalOf(error);
    setRefused({ where, refusal });
    notify.current.onRefusal(refusal);
  };

  // Leaves the change being previewed: its preview, its opening and its refusal go, and so do the answers on their way.
  const forget = () => {
    changing.current++;
    busy.current = false;
    previewing.current = null;
    setOpening(false);
    setChange(null);
    setPreview(null);
    setPreviewFrom(null);
    setOpened(null);
    setRefused(null);
  };

  // What was previewed no longer matches what the person typed.
  const stale = (made: Made) => {
    if (busy.current) {
      return;
    }
    if (now.current.previewFrom === made || previewing.current === made) {
      forget();
    }
  };

  // One read of a zone: dropped when a later one was asked, or the screen ended, before it answered.
  const read = <T,>(zone: keyof typeof asking.current, ask: () => Promise<T>, apply: (answer: T) => void, failed: (error: unknown) => void) => {
    const mine = scope.current;
    const turn = ++asking.current[zone];
    const current = () => mine === scope.current && turn === asking.current[zone];
    ask().then(
      answer => {
        if (current()) {
          apply(answer);
        }
      },
      (error: unknown) => {
        if (current()) {
          failed(error);
        }
      }
    );
  };

  useEffect(() => {
    const mine = ++scope.current;
    asking.current = noQuestionAsked();
    changing.current++;
    busy.current = false;
    setFolder(null);
    setEditing(null);
    setText('');
    setThreshold('0.80');
    setChange(null);
    setPreview(null);
    setPreviewFrom(null);
    setTarget('');
    setBase('main');
    setOpened(null);
    setOpening(false);
    setRefused(null);
    setRules(null);
    setAlgorithms(null);
    setAiEngines(null);
    setMemory(null);
    setMemoryNote(null);
    setTrafficValues(null);
    setSkills(null);
    const shell = (error: unknown) => notify.current.onRefusal(refusalOf(error));
    read('folder', () => api.teamFolder(), team => {
      setFolder(team);
      setThreshold(team.confidenceThresholdValid ? team.confidenceThreshold : '0.80');
      setTarget(team.repositories[0] ? repositoryOption(team.repositories[0]) : '');
      notify.current.onRefusal(null);
    }, shell);
    read('memory', () => api.teamMemory(), setMemory, shell);
    read('traffic', () => api.dictionaryProposals(), setTrafficValues, error => refuse('memory', error));
    read('skills', () => api.teamSkills(), setSkills, shell);
    read('algorithms', () => api.algorithms(), setAlgorithms, shell);
    read('rules', () => api.auditRules(), setRules, shell);
    read('engines', () => api.aiEngines(), setAiEngines, shell);
    return () => {
      if (scope.current === mine) {
        scope.current++;
      }
    };
  }, [api]);

  const previewChange = async (where: Made, edit: TeamFolderEdit) => {
    if (busy.current) {
      return;
    }
    forget();
    previewing.current = where;
    const mine = scope.current;
    const turn = changing.current;
    try {
      const previewed = await api.previewTeamFolderChange(edit);
      if (mine !== scope.current || turn !== changing.current) {
        return;
      }
      setPreview(previewed);
      setPreviewFrom(where);
      setChange(edit);
      notify.current.onRefusal(null);
    } catch (error) {
      if (mine === scope.current && turn === changing.current) {
        refuse(where, error);
      }
    }
  };

  const options = (folder?.repositories ?? []).map(repository => ({ value: repositoryOption(repository), text: repository.name }));
  // The first repository until the person picks another that the team space still reaches.
  const chosenOption = options.some(option => option.value === target) ? target : (options[0]?.value ?? '');
  const chosen = chosenOption ? chosenRepository(chosenOption) : null;

  const edit = (name: string, dictionaryText: string) => {
    if (busy.current) {
      return;
    }
    setEditing(name);
    setText(dictionaryText);
    forget();
  };

  const cancel = () => {
    if (busy.current) {
      return;
    }
    setEditing(null);
    forget();
  };

  const previewDictionary = () => {
    if (now.current.editing === null) {
      return;
    }
    void previewChange('dictionary', { kind: 'dictionary', name: now.current.editing, text: now.current.text });
  };

  const previewThreshold = () => {
    void previewChange('threshold', { kind: 'threshold', threshold: thresholdText(now.current.threshold) });
  };

  const open = async () => {
    const edit = now.current.change;
    if (!edit || !chosen || busy.current || now.current.opened) {
      return;
    }
    const mine = scope.current;
    busy.current = true;
    setOpening(true);
    setRefused(null);
    try {
      const answer = await api.openTeamFolderChange(edit, { forge: chosen.forge, repository: chosen.name, base: now.current.base });
      // Once sent, the answer is never dropped (the pull request exists): only the end of the screen drops it.
      if (mine !== scope.current) {
        return;
      }
      setOpened(answer);
      notify.current.onRefusal(null);
    } catch (error) {
      if (mine === scope.current) {
        refuse('open', error);
      }
    } finally {
      if (mine === scope.current) {
        busy.current = false;
        setOpening(false);
      }
    }
  };

  const promote = (learned: LearnedValue) => {
    setMemoryNote(null);
    void previewChange('memory', { kind: 'memory', field: learned.field, value: learned.value });
  };

  const promoteObserved = (observed: ObservedValue) => {
    setMemoryNote(null);
    void previewChange('memory', { kind: 'observed', field: observed.field, value: observed.value });
  };

  // A discard answers the list as it now reads: the latest question about that list is the one shown.
  const discard = async <T,>(zone: 'memory' | 'traffic', ask: () => Promise<T>, apply: (answer: T) => void, value: { field: string; value: string }) => {
    if (busy.current) {
      return;
    }
    forget();
    setMemoryNote(null);
    const mine = scope.current;
    const turn = ++asking.current[zone];
    try {
      const answer = await ask();
      if (mine !== scope.current || turn !== asking.current[zone]) {
        return;
      }
      apply(answer);
      setMemoryNote({ field: value.field, value: value.value });
      notify.current.onRefusal(null);
    } catch (error) {
      if (mine === scope.current && turn === asking.current[zone]) {
        refuse('memory', error);
      }
    }
  };

  const shownRefusal = (where: Where) => (refused?.where === where ? refusalText(labels, refused.refusal) : null);
  const previewFlags = flagMessages(preview);

  return {
    label,
    algorithms: algorithms && {
      rows: algorithms.algorithms.map(row => {
        const version = algorithmVersion(row);
        return {
          key: algorithmKey(row),
          algorithm: row.algorithm,
          description: algorithmDescription(label, row.algorithm),
          version,
          checked: row.state !== 'OFF',
          ariaLabel: label(`ui.context.algorithms.aria.${row.state}`, `${row.algorithm} ${version}`),
          state: algorithmState(row),
          stateText: label(`ui.context.algorithms.state.${row.state}`)
        };
      }),
      warnings: algorithms.ignored.map(ignored => ({ key: ignored.name, text: ignoredSwitch(label, ignored) }))
    },
    rules: rules && {
      ruleset: label('ui.context.rules.ruleset', rules.ruleset),
      rows: rules.rules.map(rule => ({
        key: rule.rule,
        setting: rule.setting,
        rule: rule.rule,
        title: ruleTitle(label, rule),
        version: `v${rule.version}`,
        mark: settingMark(rule.setting),
        levelText: label(`ui.context.rules.level.${rule.setting}`)
      }))
    },
    zones: folder && {
      dictionaries: {
        rows: folder.dictionaries.map(dictionary => ({
          name: dictionary.name,
          field: dictionary.field,
          values: valueCount(label, dictionary.values),
          selected: editing === dictionary.name,
          pressed: editing === dictionary.name,
          ariaLabel: label('ui.context.editDictionary', dictionary.name),
          edit: () => edit(dictionary.name, dictionary.text)
        })),
        editor:
          editing === null
            ? null
            : {
                heading: label('ui.context.content', editing),
                text,
                setText: typed => {
                  if (busy.current) {
                    return;
                  }
                  setText(typed);
                  stale('dictionary');
                },
                preview: previewDictionary,
                disabled: opening,
                cancel,
                refused: shownRefusal('dictionary'),
                flags: editorFlags(preview, previewFrom)
              }
      },
      memory: {
        learned: memory && {
          rows: memory.proposed.map(learned => ({
            key: memoryKey(learned),
            field: learned.field,
            value: learned.value,
            seen: seenTimes(label, learned.confirmations),
            promoteLabel: label('ui.context.memory.promoteValue', learned.field, learned.value),
            discardLabel: label('ui.context.memory.discardValue', learned.field, learned.value),
            promote: () => promote(learned),
            discard: () => void discard('memory', () => api.discardLearnedValue(learned.field, learned.value), setMemory, learned)
          })),
          none: label('ui.context.memory.none', memory.threshold),
          promoted: memory.promoted.length
            ? label('ui.context.memory.promoted', memory.promoted.map(file => file.file).join(', '), memory.promoted.map(file => file.field).join(', '))
            : null
        },
        traffic: trafficValues && {
          rows: trafficValues.proposed.map(observed => ({
            key: trafficValueKey(observed),
            field: observed.field,
            value: observed.value,
            seen: seenTimes(label, observed.observations),
            dictionary: observed.dictionary,
            promoteLabel: label('ui.context.traffic.promoteValue', observed.field, observed.value, observed.dictionary),
            discardLabel: label('ui.context.memory.discardValue', observed.field, observed.value),
            promote: () => promoteObserved(observed),
            discard: () =>
              void discard('traffic', () => api.discardObservedValue(observed.field, observed.value), setTrafficValues, observed)
          })),
          none: label('ui.context.traffic.none', trafficValues.threshold)
        },
        note: memoryNote ? label('ui.context.memory.discarded', memoryNote.field, memoryNote.value) : null,
        refused: shownRefusal('memory')
      },
      skills: {
        noAi: Boolean(aiEngines) && !usesAi(aiEngines),
        list: skills && {
          rows: skills.skills.map(skill => {
            const commit = skillCommit(skill);
            return {
              key: skillKey(skill),
              name: skill.name,
              agent: skill.kind === 'agent',
              origin: skillOrigin(label, skill),
              commit: commit ? label('ui.context.skills.commit', commit) : null,
              commitTitle: skill.commit ?? '',
              description: skill.description
            };
          }),
          refused: skills.refused.map(file => ({
            key: skillKey(file),
            origin: skillOrigin(label, file),
            file: file.file,
            reason: skillRefusal(label, file)
          }))
        }
      },
      ai: {
        administration: {
          href: '#admin',
          open: event => {
            // Never the address: inside Microcks, a hash is handed to its own router.
            event.preventDefault();
            notify.current.onAdministration?.();
          }
        },
        engines: aiEngines && {
          rows: aiEngineRows(aiEngines).map(row => ({
            key: row.provider ?? 'none',
            used: row.used,
            name: engineName(label, row.provider),
            model: row.model,
            useText: label(row.used ? 'ui.context.ai.used' : 'ui.context.ai.use'),
            noneHint: row.provider === null
          }))
        },
        threshold: {
          value: threshold,
          setValue: moved => {
            if (busy.current) {
              return;
            }
            setThreshold(moved);
            stale('threshold');
          },
          output: thresholdText(threshold),
          invalid: folder.confidenceThresholdValid ? null : label('ui.context.thresholdInvalid', folder.confidenceThreshold),
          preview: previewThreshold,
          disabled: opening,
          refused: shownRefusal('threshold')
        }
      }
    },
    change:
      preview && {
        chips: { target: chosen?.name ?? null, base, branch: preview.branch },
        file: { path: preview.path, added: `+${preview.addedLines}`, removed: `−${preview.removedLines}` },
        diff: {
          path: preview.path,
          lines: preview.diff.map((line, index) => ({ key: `${index}`, kind: diffKind(line), text: diffLine(line) }))
        },
        pullRequest: {
          title: preview.title,
          body: preview.body,
          bodyRows: previewFlags.length ? 6 : 3,
          flags: previewFlags,
          target: chosen
            ? {
                value: chosenOption,
                options,
                choose: setTarget,
                base,
                setBase,
                open: () => void open(),
                openText: label('ui.context.open', forgeName(chosen.forge)),
                disabled: opening || Boolean(opened)
              }
            : null,
          refused: shownRefusal('open'),
          opened: opened ? { address: opened.address } : null
        }
      }
  };
};
