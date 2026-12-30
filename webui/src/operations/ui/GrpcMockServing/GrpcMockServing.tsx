import type { Label } from '../../../shared/kernel/labels';
import type { GrpcMethodView } from '../../application/grpc';

export type GrpcMockServingProps = { label: Label; method: GrpcMethodView };

// What the mock serves of the method, and where it answers; the setting to fill when Foundry does not know it.
export const GrpcMockServing = ({ label, method: { read, address } }: GrpcMockServingProps) => (
  <section className="card" aria-labelledby="grpc-mock">
    <h4 id="grpc-mock">{label('ui.grpc.mock.title')}</h4>
    {read ? <p className="note">{read.mock}</p> : null}
    <p className="note">{address.text}{address.address ? <> <code>{address.address}</code></> : null}</p>
    {address.help ? <p className="note">{address.help}</p> : null}
  </section>
);
