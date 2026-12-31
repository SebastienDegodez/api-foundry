import { SideNavigation } from './SideNavigation/SideNavigation';
import { TabNavigation } from './TabNavigation/TabNavigation';
import type { NavigationViewModel } from './useNavigationViewModel';

export type NavigationViewProps = { viewModel: NavigationViewModel };

// Zone 2 of Foundry standalone (PRD §19): the menu of the team. Inside a host page its screens are the tabs of the page.
export const NavigationView = ({ viewModel: vm }: NavigationViewProps) => (vm.inOneRow
  ? <TabNavigation label={vm.label} entries={vm.entries} onScreen={vm.onScreen} />
  : <SideNavigation label={vm.label} entries={vm.entries} onScreen={vm.onScreen} links={vm.links} onConnect={vm.onConnect} />);
