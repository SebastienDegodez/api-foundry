// The ViewModel of the Settings screen (PRD §19, zones 1 to 6). Zone 2 « Divergence handling » (E2.6, E2.10, E2.13, §10,
// §14): how the team space follows its divergences up, read from its team folder. Zone 3 « Outputs » (E1.5): a pull
// request on each forge the space has a repository on, and the ZIP, always. Zone 4 « Language »: the language of the
// space's pull requests and reports (§10, §11 Languages); the interface language stays the one each person picks in the
// shell. Zone 5 « Retention » (§11 Données, H3). Zone 6 « Microcks »: the instance's Microcks and whether it answers,
// asked on its own so that an unreachable Microcks holds no other zone back (NFR-003). « Save » proposes the changed
// language and retention as one pull request on .foundry/config.yaml (E5.3): Foundry writes nothing until a person opens
// it.
// Every answer is dropped when it is no longer the one asked for last: each zone has its own counter (a read the person
// does not wait for) and the previewed change has one (a preview answered after the language or the retention moved, a
// pull request opened for a preview that is gone); the end of the screen closes them all. An action targets what the
// screen shows now: the change previewed, the repository and base branch picked at the click.
import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import type {
  DivergenceFollowUps,
  MicrocksConnection,
  OpenedPullRequest,
  SettingsChange,
  SpaceSettings,
  StorageConnection,
  TeamFolder,
  TeamFolderChange
} from '../../shared/kernel/foundry';
import type { SettingsGateway } from '../application/SettingsGateway';
import { useOnChange } from '../../shared/useOnChange/useOnChange';
import { chosenRepository, repositoryOption } from '../../shared/kernel/repository';
import { diffKind, diffLine } from '../../shared/kernel/diff';
import { MODES } from '../application/settings';
import { labelOf, refusalOf, refusalText, type Labels, type Refusal } from '../../shared/kernel/labels';
import { forgeName } from '../../shared/application/forge';
import { LANGUAGES, changedSettings, type DatabaseStatus, databaseStatus, microcksStatus, outputs, refusedField } from '../application/settings';

export type SettingsViewModelInput = {
  api: SettingsGateway;
  labels: Labels;
  // The team space named in the intro (GET /api/team-space), read by the shell.
  teamSpace?: string | undefined;
  onRefusal: (refusal: Refusal | null) => void;
};

// What a refusal is shown next to: the language, the retention or the pull request.
type Where = 'language' | 'retention' | 'open';

export type SettingsViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  intro: string;
  // Why who reads the settings changes none of them; null when they may, or until the settings are read.
  missingRight: string | null;
  save: { run: () => void; disabled: boolean; unchanged: string | null };
  // Zone 2, once the follow-ups are read.
  divergences: {
    modes: { mode: string; checked: boolean; name: string; hint: string; hintId: string }[];
    overrides: { key: string; api: string; mode: string }[];
    noOverride: string | null;
    update: string;
    rules: { key: string; rule: string; treatment: string; treatmentText: string }[];
  } | null;
  outputs: {
    github: boolean;
    zip: boolean;
    azure: { offered: boolean; hint: string };
    githubHint: string;
    target: string;
  };
  language: {
    value: string;
    setValue: (value: string) => void;
    disabled: boolean;
    blankOption: boolean;
    options: { value: string; text: string }[];
    invalid: string | null;
    refused: string | null;
  };
  retention: {
    value: string;
    setValue: (value: string) => void;
    disabled: boolean;
    invalid: string | null;
    refused: string | null;
    hint: string;
  };
  microcks: { status: string; statusText: string; url: string; account: string; unreachable: boolean };
  // The database of the instance (#618 AC-04), read only: the administrator chooses it.
  database: { status: DatabaseStatus; statusText: string; mode: string; unavailable: boolean };
  // The pull request the change would open, once previewed.
  change: {
    chips: { target: string | null; base: string; branch: string };
    file: { path: string; added: string; removed: string };
    diff: { path: string; lines: { key: string; kind: string; text: string }[] };
    pullRequest: {
      title: string;
      body: string;
      target: {
        value: string;
        options: { value: string; text: string }[];
        choose: (option: string) => void;
        base: string;
        setBase: (base: string) => void;
        open: () => void;
        openText: string;
        disabled: boolean;
      } | null;
      refused: string | null;
      opened: { address: string } | null;
    };
  } | null;
};

export const useSettingsViewModel = ({ api, labels, teamSpace = '', onRefusal }: SettingsViewModelInput): SettingsViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const notify = useRef({ onRefusal });
  // Written during the commit, before any answer or click reads it (handlers read it too: no useEffectEvent).
  useLayoutEffect(() => {
    notify.current = { onRefusal };
  }, [onRefusal]);

  const [handling, setHandling] = useState<DivergenceFollowUps | null>(null);
  const [folder, setFolder] = useState<TeamFolder | null>(null);
  const [read, setRead] = useState<SpaceSettings | null>(null);
  // Undefined while Foundry has not answered, null when the question itself failed.
  const [microcks, setMicrocks] = useState<MicrocksConnection | null | undefined>(undefined);
  const [storage, setStorage] = useState<StorageConnection | null | undefined>(undefined);
  const [language, setLanguage] = useState('en');
  const [retention, setRetention] = useState('7');
  const [preview, setPreview] = useState<TeamFolderChange | null>(null);
  const [change, setChange] = useState<SettingsChange | null>(null);
  const [opened, setOpened] = useState<OpenedPullRequest | null>(null);
  const [opening, setOpening] = useState(false);
  // The refusal as it came, written again whenever the language changes.
  const [refused, setRefused] = useState<{ where: Where; refusal: Refusal } | null>(null);
  const [unchanged, setUnchanged] = useState(false);
  const [target, setTarget] = useState('');
  const [base, setBase] = useState('main');

  // The screen of one API: a new API, or the end of the screen, closes it.
  const scope = useRef(0);
  // The previewed change has one too: leaving it (an input moved, a new Save) drops what was asked for it.
  const changing = useRef(0);
  const busy = useRef(false);
  // What the screen shows now, read when the person acts.
  const now = useRef({ read, language, retention, change, target, base, opened, folder });
  useLayoutEffect(() => {
    now.current = { read, language, retention, change, target, base, opened, folder };
  }, [read, language, retention, change, target, base, opened, folder]);

  const refuse = (where: Where, error: unknown) => {
    const refusal = refusalOf(error);
    setRefused({ where, refusal });
    notify.current.onRefusal(refusal);
  };

  // Leaves the change being previewed: its preview, its opening and its refusal go, and so do the answers on their way.
  const forget = () => {
    changing.current++;
    busy.current = false;
    setOpening(false);
    setPreview(null);
    setChange(null);
    setOpened(null);
    setRefused(null);
    setUnchanged(false);
  };

  // One read: dropped when the screen ended (or moved to another API) before it answered.
  const ask = <T,>(question: () => Promise<T>, apply: (answer: T) => void, failed: (error: unknown) => void) => {
    const mine = scope.current;
    const current = () => mine === scope.current;
    question().then(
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

  // A new API starts the screen again, from the very render that shows it.
  useOnChange([api], () => {
    setHandling(null);
    setFolder(null);
    setRead(null);
    setMicrocks(undefined);
    setStorage(undefined);
    setLanguage('en');
    setRetention('7');
    setPreview(null);
    setChange(null);
    setOpened(null);
    setOpening(false);
    setRefused(null);
    setUnchanged(false);
    setTarget('');
    setBase('main');
  });

  // Closed during the commit of a new API, before any answer of the previous one can be read as current.
  useLayoutEffect(() => {
    const mine = ++scope.current;
    changing.current++;
    busy.current = false;
    return () => {
      if (scope.current === mine) {
        scope.current++;
      }
    };
  }, [api]);

  useEffect(() => {
    const shell = (error: unknown) => notify.current.onRefusal(refusalOf(error));
    ask(() => api.divergenceFollowUps(), setHandling, shell);
    ask(() => api.teamFolder(), team => {
      setFolder(team);
      setTarget(team.repositories[0] ? repositoryOption(team.repositories[0]) : '');
    }, shell);
    ask(() => api.spaceSettings(), settings => {
      setRead(settings);
      setLanguage(settings.languageValid ? settings.language : '');
      setRetention(settings.retentionDays);
    }, shell);
    ask(() => api.microcksConnection(), setMicrocks, () => setMicrocks(null));
    ask(() => api.storageConnection(), setStorage, () => setStorage(null));
  }, [api]);

  async function save() {
    if (busy.current) {
      return;
    }
    forget();
    const { read: settings, language: chosenLanguage, retention: typed } = now.current;
    if (!settings) {
      return;
    }
    const changed = changedSettings(settings, chosenLanguage, typed);
    if (!Object.keys(changed).length) {
      setUnchanged(true);
      return;
    }
    const mine = scope.current;
    const turn = changing.current;
    try {
      const previewed = await api.previewSpaceSettings(changed);
      if (mine !== scope.current || turn !== changing.current) {
        return;
      }
      setPreview(previewed);
      setChange(changed);
      notify.current.onRefusal(null);
    } catch (error) {
      if (mine === scope.current && turn === changing.current) {
        refuse(refusedField(refusalOf(error).reason, changed), error);
      }
    }
  }

  const options = (folder?.repositories ?? []).map(repository => ({ value: repositoryOption(repository), text: repository.name }));
  // The first repository until the person picks another that the team space still reaches.
  const chosenOption = options.some(option => option.value === target) ? target : (options[0]?.value ?? '');
  const chosen = chosenOption ? chosenRepository(chosenOption) : null;

  async function open() {
    const edit = now.current.change;
    if (!edit || !chosen || busy.current || now.current.opened) {
      return;
    }
    const mine = scope.current;
    busy.current = true;
    setOpening(true);
    setRefused(null);
    try {
      const answer = await api.openSpaceSettings(edit, { forge: chosen.forge, repository: chosen.name, base: now.current.base });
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
  }

  const shownRefusal = (where: Where) => (refused?.where === where ? refusalText(labels, refused.refusal) : null);
  const offered = outputs(folder?.repositories);
  const status = microcksStatus(microcks);
  const database = databaseStatus(storage);
  const languageInvalid = read && !read.languageValid;

  return {
    label,
    intro: label('ui.settings.intro', teamSpace || '—'),
    missingRight: read && !read.manageable ? label('ui.settings.missing', teamSpace || '—') : null,
    save: { run: () => void save(), disabled: !read || opening, unchanged: unchanged ? label('ui.settings.unchanged') : null },
    divergences: handling && {
      modes: MODES.map(mode => ({
        mode,
        checked: handling.mode === mode,
        name: label(`ui.settings.mode.${mode}`),
        hint: label(`ui.settings.mode.${mode}.hint`),
        hintId: `mode-${mode}-hint`
      })),
      overrides: handling.apis.map(override => ({
        key: `${override.apiName} ${override.apiVersion}`,
        api: `${override.apiName} ${override.apiVersion}`,
        mode: label(`ui.settings.mode.${override.mode}`)
      })),
      noOverride: handling.apis.length ? null : label('ui.settings.noOverride'),
      update: label(`ui.settings.update.${handling.update}`),
      rules: handling.rules.map(rule => ({
        key: rule.rule,
        rule: rule.rule,
        treatment: rule.treatment,
        treatmentText: label(`ui.settings.treatment.${rule.treatment}`)
      }))
    },
    outputs: {
      github: offered.github,
      zip: offered.zip,
      githubHint: label('ui.settings.outputs.branch'),
      azure: {
        offered: offered.azureDevOps,
        hint: label(offered.azureDevOps ? 'ui.settings.outputs.branch' : 'ui.settings.outputs.notAllowed')
      },
      target: offered.target
    },
    language: {
      value: language,
      setValue: chosenLanguage => {
        if (busy.current) {
          return;
        }
        setLanguage(chosenLanguage);
        forget();
      },
      disabled: !read?.manageable || opening,
      blankOption: Boolean(languageInvalid),
      options: LANGUAGES.map(code => ({ value: code, text: label(`ui.settings.language.${code}`) })),
      invalid: read && languageInvalid ? label('ui.settings.language.invalid', read.language) : null,
      refused: shownRefusal('language')
    },
    retention: {
      value: retention,
      setValue: typed => {
        if (busy.current) {
          return;
        }
        setRetention(typed);
        forget();
      },
      disabled: !read?.manageable || opening,
      invalid:
        read && !read.retentionValid
          ? label('ui.settings.retention.invalid', read.retentionDays, read.retentionMinimum, read.retentionMaximum)
          : null,
      refused: shownRefusal('retention'),
      hint: label('ui.settings.retention.hint', read?.retentionMinimum ?? 1, read?.retentionMaximum ?? 30)
    },
    microcks: {
      status,
      statusText: label(`ui.settings.microcks.${status}`),
      url: microcks?.url ?? '',
      account: microcks?.serviceAccount ?? '',
      unreachable: status === 'unreachable'
    },
    database: {
      status: database,
      statusText: label(`ui.settings.database.${database}`),
      mode: storage ? label(`ui.settings.database.mode.${storage.mode}`) : '',
      unavailable: database === 'unavailable'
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
