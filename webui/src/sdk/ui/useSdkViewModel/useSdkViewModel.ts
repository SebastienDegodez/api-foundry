// The ViewModel of the « SDK » panel of an API (FR-401, FR-410, FR-411, EP-004-S02): the .NET card, the command that has
// Kiota generate the typed client in the person's repository and, beside it, the one of the operations used, an operation of
// the API as example (EP-004-S04), each copied as it is with one click, the packages of Kiota to add
// to the .NET project, the call of the client aimed at the mock, where the client comes from and what is checked before
// release, with the date of the last proof of Kiota, the dated audit and divergences of the API and how many of its verified
// examples were replayed against the mock (EP-004-S03). Read only. The generator, the page of the API and its entry in the
// catalogue are read each on its own: the generator failing is a refusal
// the shell shows, the page or the catalogue failing only leaves their facts out. An answer is dropped when it is no longer
// the one asked for (another API, a new gateway, or the end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { ApiPage, CatalogueApi, ClientGenerator, SdkRepository } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { SdkGateway } from '../../application/SdkGateway';
import { checkedLines, exampleOperation, originRows, readApiPage, readCatalogueEntry, readClientGenerator, readSdkRepositories, sdkLines, sdkRepositoryLines, verifiedLine, type OriginRow, type SdkLines, type SdkRepositoryLine, type VerifiedLine } from '../../application/sdk';

export type SdkViewModelInput = {
  api: SdkGateway;
  // The name of the API whose page is open.
  name: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Writes the command where the person pastes it; the browser's clipboard by default.
  copyText?: (text: string) => Promise<void>;
};

export type SdkViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // Once the generator is read.
  lines: SdkLines | null;
  origin: OriginRow[];
  // Once the entry of the API in the catalogue is read: how many verified examples were replayed against the mock.
  verified: VerifiedLine | null;
  checked: string[];
  // The SDK repositories an administrator gave to Foundry for the API (EP-007): « .NET · à initialiser »; none before.
  repositories: SdkRepositoryLine[];
  copied: boolean;
  // Copies one of the commands of the panel, as it is.
  copy: (command: string) => void;
};

const clipboard = (text: string) => navigator.clipboard.writeText(text);

export function useSdkViewModel({ api, name, labels, onRefusal, copyText = clipboard }: SdkViewModelInput): SdkViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [generator, setGenerator] = useState<ClientGenerator | null>(null);
  const [page, setPage] = useState<ApiPage | null>(null);
  const [entry, setEntry] = useState<CatalogueApi | null>(null);
  const [repositories, setRepositories] = useState<SdkRepository[]>([]);
  const [copied, setCopied] = useState(false);
  // The reading of one API through one gateway: another API, a new gateway, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setGenerator(null);
    setPage(null);
    setEntry(null);
    setRepositories([]);
    setCopied(false);
    readClientGenerator(api).then(read => {
      if (thisReading === reading.current) {
        setGenerator(read);
      }
    }, error => thisReading === reading.current && reportRefusal(refusalOf(error)));
    readApiPage(api, name).then(read => {
      if (thisReading === reading.current) {
        setPage(read);
      }
    }, () => undefined);
    readSdkRepositories(api, name).then(read => {
      if (thisReading === reading.current) {
        setRepositories(read);
      }
    }, () => undefined);
    readCatalogueEntry(api, name).then(read => {
      if (thisReading === reading.current) {
        setEntry(read);
      }
    }, () => undefined);
    return () => {
      reading.current++;
    };
  }, [api, name]);

  const lines = generator && sdkLines(label, name, page?.mockUrl ?? null, generator, exampleOperation(page));
  return {
    label,
    lines,
    origin: originRows(label, page?.version ?? null, generator, entry),
    verified: entry && verifiedLine(label, entry),
    checked: checkedLines(label),
    repositories: sdkRepositoryLines(label, repositories),
    copied,
    copy: command => {
      if (lines) {
        const thisReading = reading.current;
        copyText(command).then(() => thisReading === reading.current && setCopied(true), error => onRefusal(refusalOf(error)));
      }
    },
  };
}
