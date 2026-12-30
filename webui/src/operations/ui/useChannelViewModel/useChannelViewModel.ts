// The ViewModel of the channel of an operation of an Events API (FR-101, FR-103): the channel as Foundry read it, the message
// shown and its example, the first of each until the person chooses another, and what they copied of the mock. An answer that arrives once another operation, API or gateway is asked, or
// after the end of the screen, is dropped; a refusal is shown by the shell.
import { useEffect, useEffectEvent, useMemo, useRef, useState } from 'react';
import type { EventChannelPage } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { channelView, type ChannelView, type MessageView } from '../../application/channels';
import { examplesOf, type ExampleView } from '../../application/channelMocks';
import type { OperationsGateway } from '../../application/OperationsGateway';

export type ChannelViewModelInput = {
  api: Pick<OperationsGateway, 'eventChannel'>;
  // The API and the operation chosen, as its page names them.
  name: string;
  operation: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Writes a value of the mock where the person pastes it; the browser's clipboard by default.
  copyText?: (text: string) => Promise<void>;
};

export type ChannelViewModel = {
  label: Label;
  // None until Foundry answered.
  channel: ChannelView | null;
  // None for a channel without message.
  message: MessageView | null;
  chooseMessage: (key: string) => void;
  // The examples to read with the message shown, and the one shown; none without example.
  examples: ExampleView[];
  example: ExampleView | null;
  chooseExample: (key: string) => void;
  // The example shown in the console of Microcks, else the operation; none when Foundry knows no address.
  microcksUrl: string | null;
  copy: (value: string) => void;
  // Once the last value asked is in the clipboard.
  copied: boolean;
};

const clipboard = (text: string) => navigator.clipboard.writeText(text);

export function useChannelViewModel({ api, name, operation, labels, onRefusal, copyText = clipboard }: ChannelViewModelInput): ChannelViewModel {
  const label = useMemo<Label>(() => (key, ...parameters) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal) => onRefusal(refusal));
  const [page, setPage] = useState<EventChannelPage | null>(null);
  const [chosen, setChosen] = useState<string | null>(null);
  const [chosenExample, setChosenExample] = useState<string | null>(null);
  const [copied, setCopied] = useState(false);
  // The reading a copy belongs to: one that ends after the person left the operation says nothing.
  const reading = useRef(0);

  useEffect(() => {
    let asked = true;
    setPage(null);
    setChosen(null);
    setChosenExample(null);
    setCopied(false);
    api.eventChannel(name, operation).then(answer => asked && setPage(answer), error => asked && reportRefusal(refusalOf(error)));
    return () => {
      asked = false;
      reading.current++;
    };
  }, [api, name, operation]);

  const channel = useMemo(() => page && channelView(label, page), [label, page]);
  const message = channel?.messages.find(one => one.key === chosen) ?? channel?.messages[0] ?? null;
  const examples = examplesOf(channel?.mock ?? null, message?.key ?? null);
  const example = examples.find(one => one.key === chosenExample) ?? examples[0] ?? null;
  return {
    label,
    channel,
    message,
    chooseMessage: setChosen,
    examples,
    example,
    chooseExample: setChosenExample,
    microcksUrl: example?.microcksUrl ?? channel?.mock?.microcksUrl ?? null,
    copy: value => {
      const thisReading = reading.current;
      setCopied(false);
      copyText(value).then(() => thisReading === reading.current && setCopied(true), error => onRefusal(refusalOf(error)));
    },
    copied
  };
}
