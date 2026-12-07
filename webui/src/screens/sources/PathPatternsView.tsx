import { Fragment } from 'react';
import { PatternCorrection } from './PatternCorrection/PatternCorrection';
import { PatternJournal } from './PatternJournal/PatternJournal';
import { PatternRow } from './PatternRow/PatternRow';
import type { PathPatternsViewModel } from './usePathPatternsViewModel';

export type PathPatternsViewProps = { viewModel: PathPatternsViewModel };

// The path patterns zone of the Sources screen (PRD §19, Sources, zone 2): markup only.
export const PathPatternsView = ({ viewModel: vm }: PathPatternsViewProps) => {
  const { label, table, journal } = vm;
  return (
    <section id="path-patterns" className="zone card" aria-labelledby="path-patterns-title">
      <div className="title-row">
        <h3 id="path-patterns-title" tabIndex={-1} ref={vm.titleNode}>{label('ui.sources.patterns')}</h3>
        {vm.algorithm ? <span className="algorithm">{vm.algorithm}</span> : null}
      </div>
      <p className="intro">{label('ui.sources.patterns.intro')}</p>
      {vm.unreached.map(source => (
        <p key={source.key} className="unreached" role="status">{source.text}</p>
      ))}
      {table ? (
        <>
          <table>
            <thead>
              <tr>
                <th scope="col">{label('ui.sources.patterns.pattern')}</th>
                <th scope="col">{label('ui.sources.patterns.namedFrom')}</th>
                <th scope="col" className="number">{label('ui.sources.patterns.calls')}</th>
                <th scope="col">{label('ui.sources.patterns.observed')}</th>
                <th scope="col">{label('ui.sources.patterns.status')}</th>
                <th scope="col"><span className="hidden">{label('ui.sources.patterns.correct')}</span></th>
              </tr>
            </thead>
            <tbody>
              {table.rows.map(row => (
                <Fragment key={row.key}>
                  <PatternRow label={label} row={row} />
                  {row.correction ? <PatternCorrection label={label} correction={row.correction} /> : null}
                </Fragment>
              ))}
            </tbody>
          </table>
          {table.hidden ? <p id="patterns-hidden" className="muted">{table.hidden}</p> : null}
        </>
      ) : null}
      {vm.none ? <p className="muted">{label('ui.sources.patterns.none')}</p> : null}
      {journal ? <PatternJournal label={label} journal={journal} /> : null}
    </section>
  );
};
