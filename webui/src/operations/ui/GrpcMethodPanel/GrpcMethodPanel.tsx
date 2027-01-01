import { CallText } from '../CallText/CallText';
import { GrpcContract } from '../GrpcContract/GrpcContract';
import { GrpcMockServing } from '../GrpcMockServing/GrpcMockServing';
import { MockExamples } from '../MockExamples/MockExamples';
import type { GrpcMethodViewModel } from '../useGrpcMethodViewModel/useGrpcMethodViewModel';
import './GrpcMethodPanel.css';

// A method of a gRPC service: what the contract says of it, what the mock of Microcks serves of it and where, the examples of the mock, then
// its call, each text with its own button. What Foundry could not read is said in its place, and the examples stay beside: Microcks holds them.
export const GrpcMethodPanel = ({ vm }: { vm: GrpcMethodViewModel }) => {
  const { label, method, copied } = vm;
  if (!method) {
    return null;
  }
  const { note, read, mock } = method;
  // No examples are said only of a method Foundry knows nothing of.
  if (!mock) {
    return <p className="empty" role="status">{note}</p>;
  }
  return (
    <article className="operation grpc-method">
      {note ? <p className="empty" role="status">{note}</p> : null}
      {read ? <GrpcContract vm={vm} read={read} /> : null}
      <GrpcMockServing label={label} method={method} />
      <MockExamples label={label} protocol="grpc" mock={mock} example={vm.example} chooseExample={vm.chooseExample} copy={vm.copy} copied={copied} />
      {read ? (
        <section className="card" aria-labelledby="grpc-call">
          <h4 id="grpc-call">{label('ui.grpc.call')}</h4>
          {read.callNotes.map(text => <p key={text} className="note">{text}</p>)}
          {read.call.map(text => (
            <CallText key={text.key} text={text} copied={copied === text.key ? label('ui.grpc.call.copied') : ''} copy={vm.copy} />
          ))}
        </section>
      ) : null}
    </article>
  );
};
