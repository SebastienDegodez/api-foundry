// The page « Rejoindre un espace » (A2.10): the address the requests carry, then the spaces, each with what may be asked. Shown to
// a person of no team space in place of the screens of a team, and from the top bar to anyone.
import { JoinableSpaceList } from '../JoinableSpaceList/JoinableSpaceList';
import type { JoinViewModel } from '../useJoinViewModel/useJoinViewModel';
import './JoinView.css';

export type JoinViewProps = { viewModel: JoinViewModel };

export const JoinView = ({ viewModel: vm }: JoinViewProps) => (
  <section id="join" aria-labelledby="join-title">
    <h2 id="join-title">{vm.title}</h2>
    <p className="lead">{vm.intro}</p>
    {vm.unverified ? <p className="card unverified">{vm.label('ui.join.unverified')}</p> : null}
    {vm.list ? <JoinableSpaceList label={vm.label} list={vm.list} address={vm.address} /> : null}
    <output>{vm.said}</output>
    {vm.refusal ? <p className="refusal" role="alert">{vm.refusal}</p> : null}
  </section>
);
