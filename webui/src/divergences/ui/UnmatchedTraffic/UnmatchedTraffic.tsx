import { UnmatchedFlow } from '../UnmatchedFlow/UnmatchedFlow';
import type { TrafficCoverageViewModel } from '../useTrafficCoverageViewModel';

export type UnmatchedTrafficProps = {
  label: TrafficCoverageViewModel['label'];
  unmatched: TrafficCoverageViewModel['unmatched'];
};

// The traffic no contract claims, each flow with its host and the line that would bind it.
export const UnmatchedTraffic = ({ label, unmatched }: UnmatchedTrafficProps) => (
  <section id="unmatched-traffic" className="zone card" aria-labelledby="unmatched-traffic-title">
    <h3 id="unmatched-traffic-title">{label('ui.divergences.unmatched')}</h3>
    <p className="intro">{label('ui.divergences.unmatched.intro')}</p>
    {unmatched.flows.length > 0 ? (
      <>
        <div className="scroll">
          <table>
            <thead>
              <tr>
                <th scope="col">{label('ui.divergences.service')}</th>
                <th scope="col">{label('ui.divergences.host')}</th>
                <th scope="col" className="number">{label('ui.divergences.exchanges')}</th>
                <th scope="col"><span className="hidden">{label('ui.divergences.addMapping')}</span></th>
              </tr>
            </thead>
            <tbody>
              {unmatched.flows.map(flow => <UnmatchedFlow key={flow.key} flow={flow} />)}
            </tbody>
          </table>
        </div>
        {unmatched.unlisted ? <p id="unmatched-unlisted" className="muted">{unmatched.unlisted}</p> : null}
      </>
    ) : unmatched.none ? (
      <p className="muted">{label('ui.divergences.unmatched.none')}</p>
    ) : null}
    {unmatched.unnamed ? <p id="unmatched-unnamed" className="muted">{unmatched.unnamed}</p> : null}
  </section>
);
