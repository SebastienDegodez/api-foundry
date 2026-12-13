import { useEffect } from 'react';
import { TutorialChoice } from '../TutorialChoice/TutorialChoice';
import type { TutorialLauncherViewModel } from '../useTutorialLauncherViewModel/useTutorialLauncherViewModel';

export type TutorialLauncherProps = { viewModel: TutorialLauncherViewModel };

// The tutorial button of the top bar and its menu: the tour of the page open, then the main journeys. Escape closes it.
export const TutorialLauncher = ({ viewModel: vm }: TutorialLauncherProps) => {
  const { open, onDismiss } = vm;
  useEffect(() => {
    if (!open) {
      return undefined;
    }
    const close = (event: KeyboardEvent) => {
      if (event.key === 'Escape') onDismiss();
    };
    document.addEventListener('keydown', close);
    return () => document.removeEventListener('keydown', close);
  }, [open, onDismiss]);
  return (
    <div className="tutorial-launcher">
      <button type="button" className="secondary small" aria-expanded={vm.open} aria-controls="tutorial-menu" onClick={vm.onToggle}>
        {vm.label('ui.tutorial.start')}</button>
      {vm.open ? (
        <div id="tutorial-menu" className="menu">
          {vm.page ? (
            <section aria-labelledby="tutorial-menu-page">
              <h2 id="tutorial-menu-page">{vm.label('ui.tutorial.menu.page')}</h2>
              <ul><TutorialChoice choice={vm.page} onChoose={vm.onChoose} /></ul>
            </section>
          ) : null}
          <section aria-labelledby="tutorial-menu-journeys">
            <h2 id="tutorial-menu-journeys">{vm.label('ui.tutorial.menu.journeys')}</h2>
            <ul>{vm.journeys.map(choice => <TutorialChoice key={choice.id} choice={choice} onChoose={vm.onChoose} />)}</ul>
          </section>
        </div>
      ) : null}
    </div>
  );
};
