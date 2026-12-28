// The ViewModel of the Administration screen of the AI providers (PRD §19, Administration : fournisseurs IA; E4.5, §11
// Audit): its header (zone 1), the providers Foundry's settings enable with their connection and the spaces each serves
// (zone 2), the data rules Foundry applies to every AI call (zone 3) and the calls of the last thirty days (zone 4), then
// the latest calls with their input, skill, score and model. Read only: providers are set in Foundry's settings by the
// instance administrator; only an administrator reads it, and the screen shows what Foundry answers, never a secret (a
// provider says where its secret comes from, not the secret).
// The two readings are asked on their own, so that one that fails (a refusal is shown by the shell) leaves the other
// zones shown; an answer is dropped when it is no longer the one asked for (a new API, or the end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState, type FormEvent } from 'react';
import type { AiProviders, AiUsage, ClientGenerator, SdkRepositories } from '../../shared/kernel/foundry';
import type { AdminGateway } from '../application/AdminGateway';
import { callTime, chosenAmong, credentialText, enabledFor, providerRows, SDK_LANGUAGES, sdkApis, sdkLanguages, sdkRows, type SdkRow } from '../application/admin';
import { engineName } from '../../shared/application/engine';
import { labelOf, refusalOf, refusalText, type Labels, type Refusal } from '../../shared/kernel/labels';

export type AdminViewModelInput = {
  api: AdminGateway;
  labels: Labels;
  language?: string | undefined;
  // The team space named by the link back to its Context, once Foundry says which it is.
  teamSpace?: string | undefined;
  onBack: () => void;
  onRefusal: (refusal: Refusal | null) => void;
  // How many times another zone changed which APIs there are: those offered here, and their SDK repositories, are read again.
  changes?: number;
};

export type AdminViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  back: { text: string; open: (event: { preventDefault: () => void }) => void } | null;
  // Zone 2, once the providers are read.
  providers: {
    key: string;
    configured: boolean;
    name: string;
    model: string | null;
    endpoint: string;
    credential: string;
    how: string;
    enabledFor: string;
  }[] | null;
  // Zone 4, once the usage is read.
  usage: {
    callsHeading: string;
    rows: { key: string; name: string; calls: number }[];
    empty: string | null;
    unlisted: boolean;
    unreadable: string | null;
  } | null;
  // The SDK repositories (EP-007), once Foundry let the person read them: offered to an administrator only.
  sdk: {
    rows: SdkRow[];
    empty: string | null;
    apis: string[];
    api: string;
    // The languages the instance offers a repository in, the one chosen, and the name of the field of its repository; why there is no form without one.
    languages: { value: string; name: string }[];
    language: string;
    field: string;
    noLanguage: string | null;
    // The forges Foundry initialises a repository on in that language, the one chosen and how it names a repository.
    forges: { value: string; name: string }[];
    forge: string;
    example: string | undefined;
    repository: string;
    giving: boolean;
    refusal: string | null;
    chooseApi: (api: string) => void;
    chooseLanguage: (language: string) => void;
    chooseForge: (forge: string) => void;
    typeRepository: (repository: string) => void;
    give: (event: FormEvent) => void;
  } | null;
  // The latest calls, once the usage is read.
  calls: {
    empty: string | null;
    rows: { key: string; teamSpace: string; when: string; name: string; model: string; skill: string; score: string; input: string }[];
  } | null;
};

export function useAdminViewModel({ api, labels, language = 'en', teamSpace = '', onBack, onRefusal, changes = 0 }: AdminViewModelInput): AdminViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));

  const [providers, setProviders] = useState<AiProviders | null>(null);
  const [usage, setUsage] = useState<AiUsage | null>(null);
  const [repositories, setRepositories] = useState<SdkRepositories | null>(null);
  const [apis, setApis] = useState<string[]>([]);
  const [chosenApi, setChosenApi] = useState('');
  const [generator, setGenerator] = useState<ClientGenerator | null>(null);
  const [chosenLanguage, setChosenLanguage] = useState('');
  const [chosenForge, setChosenForge] = useState('');
  const [repository, setRepository] = useState('');
  const [giving, setGiving] = useState(false);
  const [sdkRefusal, setSdkRefusal] = useState<Refusal | null>(null);
  // The screen of one API: a new API, or the end of the screen, closes it.
  const scope = useRef(0);

  useEffect(() => {
    const mine = ++scope.current;
    setProviders(null);
    setUsage(null);
    const refuse = (error: unknown) => mine === scope.current && reportRefusal(refusalOf(error));
    api.aiProviders().then(read => mine === scope.current && setProviders(read), refuse);
    api.aiUsage().then(read => mine === scope.current && setUsage(read), refuse);
    setRepositories(null);
    setApis([]);
    return () => {
      scope.current++;
    };
  }, [api]);
  // The SDK repositories are offered only once read: a person who does not administer the instance is refused, which
  // the shell already shows for the providers.
  useEffect(() => {
    let current = true;
    api.sdkRepositories().then(read => current && setRepositories(read), () => undefined);
    api.catalogue({ scope: 'all', protocol: null }).then(read => current && setApis(sdkApis(read)), () => undefined);
    api.clientGenerator().then(read => current && setGenerator(read), () => undefined);
    return () => {
      current = false;
    };
  }, [api, changes]);

  // One no longer offered, as an API deleted since, is chosen no more.
  const chosen = chosenAmong(apis, chosenApi);
  const languages = sdkLanguages(generator, repositories?.repositories ?? [], chosen);
  const sdkLanguage = chosenAmong(languages, chosenLanguage);
  const forges = SDK_LANGUAGES[sdkLanguage] ?? {};
  const forge = chosenAmong(Object.keys(forges), chosenForge);
  const languageName = (value: string) => label(`ui.sdk.language.${value}`);
  const give = (event: FormEvent) => {
    event.preventDefault();
    const mine = scope.current;
    setGiving(true);
    setSdkRefusal(null);
    api.giveSdkRepository(chosen, sdkLanguage, { forge, repository: repository.trim() }).then(read => {
      if (mine === scope.current) {
        setRepositories(read);
        setRepository('');
        setGiving(false);
      }
    }, error => {
      if (mine === scope.current) {
        setSdkRefusal(refusalOf(error));
        setGiving(false);
      }
    });
  };
  const none = usage ? label('ui.admin.usage.none', usage.days) : '';
  return {
    label,
    back: teamSpace
      ? {
          text: label('ui.admin.back', teamSpace),
          open: event => {
            event.preventDefault();
            onBack();
          }
        }
      : null,
    providers: providers && providerRows(providers).map((row, index) => ({
      key: `${index} ${row.provider}`,
      configured: row.configured,
      name: engineName(label, row.provider),
      model: row.configured && row.model ? row.model : null,
      endpoint: row.configured ? row.endpoint : '',
      credential: row.configured ? credentialText(label, row) : '',
      how: row.configured ? '' : label(`ui.admin.providers.how.${row.provider}`),
      enabledFor: enabledFor(label, row)
    })),
    usage: usage && {
      callsHeading: label('ui.admin.usage.calls', usage.days),
      rows: usage.providers.map((row, index) => ({ key: `${index} ${row.provider}`, name: engineName(label, row.provider), calls: row.calls })),
      empty: usage.providers.length === 0 ? none : null,
      unlisted: usage.listed === false,
      unreadable: usage.unreadable?.length ? label('ui.admin.usage.unreadable', usage.unreadable.join(', ')) : null
    },
    sdk: repositories && {
      rows: sdkRows(label, repositories.repositories),
      empty: repositories.repositories.length === 0 ? label('ui.admin.sdk.none') : null,
      apis,
      api: chosen,
      languages: languages.map(value => ({ value, name: languageName(value) })),
      language: sdkLanguage,
      field: label('ui.admin.sdk.field', languageName(sdkLanguage)),
      noLanguage: languages.length === 0 ? label('ui.admin.sdk.noLanguage') : null,
      forges: Object.keys(forges).map(value => ({ value, name: label(`ui.setup.forge.${value}`) })),
      forge,
      example: forges[forge],
      repository,
      giving,
      refusal: sdkRefusal && refusalText(labels, sdkRefusal),
      chooseApi: setChosenApi,
      chooseLanguage: setChosenLanguage,
      chooseForge: setChosenForge,
      typeRepository: setRepository,
      give
    },
    calls: usage && {
      empty: usage.latest.length === 0 ? none : null,
      rows: usage.latest.map((call, index) => ({
        key: String(index),
        teamSpace: call.teamSpace,
        when: callTime(call.at, language),
        name: engineName(label, call.provider),
        model: call.model,
        skill: call.skill,
        score: call.score,
        input: call.input
      }))
    }
  };
}
