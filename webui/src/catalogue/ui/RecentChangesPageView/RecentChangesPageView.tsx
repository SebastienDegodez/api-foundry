import { RecentChangesPanel } from '../RecentChangesPanel/RecentChangesPanel';
import type { RecentChangesViewModel } from '../useRecentChangesViewModel/useRecentChangesViewModel';

export type RecentChangesPageViewProps = { viewModel: RecentChangesViewModel };

// « Changements », a page of the portal (EP-001-S17): its title, then the recent changes and divergences of the catalogue.
export const RecentChangesPageView = ({ viewModel: vm }: RecentChangesPageViewProps) => (
  <section id="recent-changes-page" className="recent-changes-page" aria-labelledby="recent-changes-page-title">
    <h2 id="recent-changes-page-title">{vm.title}</h2>
    <RecentChangesPanel title={vm.panel} lines={vm.lines} divergences={vm.divergences} empty={vm.empty} onOpen={vm.openChanges} />
  </section>
);
