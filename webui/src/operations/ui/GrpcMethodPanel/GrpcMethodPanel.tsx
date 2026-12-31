import { CallText } from '../CallText/CallText';
import { GrpcEnumerationChoice } from '../GrpcEnumerationChoice/GrpcEnumerationChoice';
import { GrpcMessageChoice } from '../GrpcMessageChoice/GrpcMessageChoice';
import type { GrpcMethodViewModel } from '../useGrpcMethodViewModel/useGrpcMethodViewModel';
import './GrpcMethodPanel.css';

// A method of a gRPC service: what the contract says of it, its streams and what the mock serves of them, the messages it takes and gives,
// the lists of values they name, the files the contract misses, then its call, each text with its own button. What Foundry could not read is
// said in their place.
export const GrpcMethodPanel = ({ vm }: { vm: GrpcMethodViewModel }) => {
  const { label, method, copied } = vm;
  const read = method?.read;
  if (!read) {
    return method?.note ? <p className="empty" role="status">{method.note}</p> : null;
  }
  return (
    <article className="operation grpc-method">
      {read.description ? <p className="description">{read.description}</p> : null}
      {read.deprecated ? <p className="warned">{read.deprecated}</p> : null}
      <p className="stream">{read.stream}</p>
      {read.missingFiles.length > 0 ? (
        <section className="card" aria-labelledby="grpc-missing">
          <h4 id="grpc-missing">{label('ui.grpc.missing.title')}</h4>
          <p className="note">{label('ui.grpc.missing.text')}</p>
          <ul>
            {read.missingFiles.map(file => <li key={file}><code>{file}</code></li>)}
          </ul>
        </section>
      ) : null}
      <GrpcMessageChoice label={label} group="grpc-sent" flow={read.sent} shown={vm.sent} choose={key => vm.choose('sent', key)} />
      <GrpcMessageChoice label={label} group="grpc-received" flow={read.received} shown={vm.received} choose={key => vm.choose('received', key)} />
      {vm.enumeration ? <GrpcEnumerationChoice label={label} choices={read.enumerations} shown={vm.enumeration} choose={key => vm.choose('enumeration', key)} /> : null}
      <section className="card" aria-labelledby="grpc-mock">
        <h4 id="grpc-mock">{label('ui.grpc.mock.title')}</h4>
        <p className="note">{read.mock}</p>
      </section>
      <section className="card" aria-labelledby="grpc-call">
        <h4 id="grpc-call">{label('ui.grpc.call')}</h4>
        {read.callNotes.map(text => <p key={text} className="note">{text}</p>)}
        {read.call.map(text => (
          <CallText key={text.key} text={text} copied={copied === text.key ? label('ui.grpc.call.copied') : ''} copy={vm.copy} />
        ))}
      </section>
    </article>
  );
};
