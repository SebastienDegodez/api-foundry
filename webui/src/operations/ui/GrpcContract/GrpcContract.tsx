import type { GrpcReadMethod } from '../../application/grpc';
import { GrpcEnumerationChoice } from '../GrpcEnumerationChoice/GrpcEnumerationChoice';
import { GrpcMessageChoice } from '../GrpcMessageChoice/GrpcMessageChoice';
import type { GrpcMethodViewModel } from '../useGrpcMethodViewModel/useGrpcMethodViewModel';

export type GrpcContractProps = { vm: GrpcMethodViewModel; read: GrpcReadMethod };

// What the contract says of the method: its streams, the files it misses, the messages it takes and gives, the lists of values they name.
export const GrpcContract = ({ vm, read }: GrpcContractProps) => {
  const { label } = vm;
  return (
    <>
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
    </>
  );
};
