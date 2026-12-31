import type { GrpcMethodsViewModel } from '../useGrpcMethodsViewModel/useGrpcMethodsViewModel';
import './GrpcMethodsPanel.css';

// The page of a gRPC service before a method is chosen: what the contract says of it, its methods, each with its streams and what the
// contract says of it, and the files its .proto file imports, directly or through another, which the download does not hold.
export const GrpcMethodsPanel = ({ vm }: { vm: GrpcMethodsViewModel }) => {
  const { label, methods } = vm;
  if (!methods) {
    return null;
  }
  return (
    <div className="grpc-methods operation">
      {methods.note ? <p className="empty" role="status">{methods.note}</p> : null}
      {methods.description ? <p className="description">{methods.description}</p> : null}
      {methods.deprecated ? <p className="warned">{methods.deprecated}</p> : null}
      {methods.lines.length > 0 ? (
        <section className="card" aria-labelledby="grpc-methods">
          <h4 id="grpc-methods">{label('ui.grpc.methods')}</h4>
          <ul>
            {methods.lines.map(line => (
              <li key={line.method}>
                <button type="button" className="link" onClick={() => vm.choose(line.method)}><code>{line.method}</code></button>
                {line.deprecated ? <span className="warned">{label('ui.grpc.deprecated')}</span> : null}
                {line.stream ? <p className="stream">{line.stream}</p> : null}
                {line.description ? <p>{line.description}</p> : null}
              </li>
            ))}
          </ul>
        </section>
      ) : null}
      {methods.imports.length > 0 ? (
        <section className="card" aria-labelledby="grpc-imports">
          <h4 id="grpc-imports">{label('ui.grpc.imports')}</h4>
          <p className="empty">{label('ui.grpc.imports.text')}</p>
          <ul>
            {methods.imports.map(file => <li key={file}><code>{file}</code></li>)}
          </ul>
        </section>
      ) : null}
    </div>
  );
};
