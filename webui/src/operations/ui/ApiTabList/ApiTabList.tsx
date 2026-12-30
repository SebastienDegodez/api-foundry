// The tabs of the page of an API (EP-001-S24).
import { TabList } from '../../../shared/TabList/TabList';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';

export const ApiTabList = ({ vm }: { vm: OperationPageViewModel }) => (
  <TabList id="api" label={vm.label('ui.api.tabs', vm.name)} tabs={vm.tabs} chosen={vm.tab} onChoose={vm.chooseTab} />
);
