// The ViewModel of the « SDK » panel of an API (FR-401, FR-410, FR-411, EP-004-S02): the .NET card, the command that has
// Kiota generate the typed client in the person's repository, copied as it is with one click, the packages of Kiota to add
// to the .NET project, the call of the client aimed at the mock, where the client comes from and what is checked before
// release. Read only. The generator and the page of the API are read each on its own: the generator failing is a refusal
// the shell shows, the page failing only leaves the contract and the mock out. An answer is dropped when it is no longer
// the one asked for (another API, a new gateway, or the end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { ApiPage, ClientGenerator } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { SdkGateway } from '../../application/SdkGateway';
import { checkedLines, originRows, readApiPage, readClientGenerator, sdkLines, type OriginRow, type SdkLines } from '../../application/sdk';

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
  checked: string[];
  copied: boolean;
  copy: () => void;
};

const clipboard = (text: string) => navigator.clipboard.writeText(text);

export function useSdkViewModel({ api, name, labels, onRefusal, copyText = clipboard }: SdkViewModelInput): SdkViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [generator, setGenerator] = useState<ClientGenerator | null>(null);
  const [page, setPage] = useState<ApiPage | null>(null);
  const [copied, setCopied] = useState(false);
  // The reading of one API through one gateway: another API, a new gateway, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setGenerator(null);
    setPage(null);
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
    return () => {
      reading.current++;
    };
  }, [api, name]);

  const lines = generator && sdkLines(label, name, page?.mockUrl ?? null, generator);
  return {
    label,
    lines,
    origin: originRows(label, page?.version ?? null, generator),
    checked: checkedLines(label),
    copied,
    copy: () => {
      if (lines) {
        const thisReading = reading.current;
        copyText(lines.command).then(() => thisReading === reading.current && setCopied(true), error => onRefusal(refusalOf(error)));
      }
    },
  };
}
