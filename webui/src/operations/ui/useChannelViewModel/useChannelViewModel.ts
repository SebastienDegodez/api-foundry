// The ViewModel of the channel of an operation of an Events API (FR-101, FR-103): the channel as Foundry read it, and the message
// shown, the first until the person chooses another. An answer that arrives once another operation, API or gateway is asked, or
// after the end of the screen, is dropped; a refusal is shown by the shell.
import { useEffect, useEffectEvent, useMemo, useState } from 'react';
import type { EventChannelPage } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { channelView, type ChannelView, type MessageView } from '../../application/channels';
import type { OperationsGateway } from '../../application/OperationsGateway';

export type ChannelViewModelInput = {
  api: Pick<OperationsGateway, 'eventChannel'>;
  // The API and the operation chosen, as its page names them.
  name: string;
  operation: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
};

export type ChannelViewModel = {
  label: Label;
  // None until Foundry answered.
  channel: ChannelView | null;
  // None for a channel without message.
  message: MessageView | null;
  chooseMessage: (key: string) => void;
};

export function useChannelViewModel({ api, name, operation, labels, onRefusal }: ChannelViewModelInput): ChannelViewModel {
  const label = useMemo<Label>(() => (key, ...parameters) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal) => onRefusal(refusal));
  const [page, setPage] = useState<EventChannelPage | null>(null);
  const [chosen, setChosen] = useState<string | null>(null);

  useEffect(() => {
    let asked = true;
    setPage(null);
    setChosen(null);
    api.eventChannel(name, operation).then(answer => asked && setPage(answer), error => asked && reportRefusal(refusalOf(error)));
    return () => {
      asked = false;
    };
  }, [api, name, operation]);

  const channel = useMemo(() => page && channelView(label, page), [label, page]);
  return {
    label,
    channel,
    message: channel?.messages.find(message => message.key === chosen) ?? channel?.messages[0] ?? null,
    chooseMessage: setChosen
  };
}
