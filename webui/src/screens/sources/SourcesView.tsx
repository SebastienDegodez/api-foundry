import type { ReactNode } from 'react';
import { CollectorConfiguration } from './CollectorConfiguration/CollectorConfiguration';
import { Repositories } from './Repositories/Repositories';
import { TrafficListener } from './TrafficListener/TrafficListener';
import type { SourcesViewModel } from './useSourcesViewModel';

export type SourcesViewProps = {
  viewModel: SourcesViewModel;
  // The contracts and the path patterns (zone 2), each with its own ViewModel, between the heading and the columns.
  contracts: ReactNode;
  patterns: ReactNode;
};

// The Sources screen (PRD §19, Sources): markup only, everything it shows comes ready from the ViewModel.
export const SourcesView = ({ viewModel: vm, contracts, patterns }: SourcesViewProps) => {
  const { label } = vm;
  return (
    <section id="sources" className="sources" aria-label={label('ui.tab.sources')}>
      <header className="zone heading">
        <h2>{label('ui.sources.title')}</h2>
        <p>{label('ui.sources.intro')}</p>
      </header>

      {contracts}

      {patterns}

      <div className="columns">
        <TrafficListener label={label} listener={vm.listener} har={vm.har} candidates={vm.candidates} />
        <CollectorConfiguration label={label} collector={vm.collector} />
      </div>

      <Repositories label={label} repositories={vm.repositories} />
    </section>
  );
};
