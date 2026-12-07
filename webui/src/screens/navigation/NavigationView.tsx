import { GroupedNavigation } from './GroupedNavigation/GroupedNavigation';
import { TabNavigation } from './TabNavigation/TabNavigation';
import type { NavigationViewModel } from './useNavigationViewModel';

export type NavigationViewProps = { viewModel: NavigationViewModel };

// Zone 2 of Foundry standalone (PRD §19): the navigation, the Overview first, then the screens grouped by what they are
// for. Inside a host page the same entries are its tabs, without groups.
export const NavigationView = ({ viewModel: vm }: NavigationViewProps) => (vm.grouped
  ? <GroupedNavigation label={vm.label} home={vm.home} groups={vm.groups} onScreen={vm.onScreen} links={vm.links} onConnect={vm.onConnect} />
  : <TabNavigation label={vm.label} home={vm.home} groups={vm.groups} onScreen={vm.onScreen} />);
