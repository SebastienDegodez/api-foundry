import { ChannelPanel } from '../ChannelPanel/ChannelPanel';
import { useChannelViewModel, type ChannelViewModelInput } from '../useChannelViewModel/useChannelViewModel';

// Joins the channel of an operation of an Events API to its View.
export const ChannelScreen = (input: ChannelViewModelInput) => <ChannelPanel vm={useChannelViewModel(input)} />;
