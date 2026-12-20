import { SdkView } from '../SdkView/SdkView';
import { useSdkViewModel, type SdkViewModelInput } from '../useSdkViewModel/useSdkViewModel';

// The « SDK » panel of an API joined to its ViewModel (EP-004-S02).
export const SdkScreen = (input: SdkViewModelInput) => <SdkView viewModel={useSdkViewModel(input)} />;
