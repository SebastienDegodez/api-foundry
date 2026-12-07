import type { GenerateViewModel, TrafficPreviewView } from '../useGenerateViewModel';

export type TrafficContractPreviewProps = Pick<GenerateViewModel, 'label'> & { preview: TrafficPreviewView };

// The contract consolidated from the traffic of a flow, previewed with its checks and the document downloaded as shown.
export const TrafficContractPreview = ({ label, preview }: TrafficContractPreviewProps) => (
  <section id="traffic-contract" className="card preview" aria-labelledby="traffic-contract-title">
    <h4 id="traffic-contract-title">{preview.title}</h4>
    <p className="caption">{preview.algorithms}</p>
    {preview.operations.length === 0 ? (
      <p id="traffic-contract-empty" className="status">{label('ui.trafficContract.empty')}</p>
    ) : null}
    {preview.operations.map(operation => (
      <article key={operation.key} className="operation" data-operation={operation.key}>
        <p className="operation-name">
          <span className="method">{operation.method}</span> <code className="path">{operation.path}</code>
          {' '}<span className="calls">{operation.calls}</span>
        </p>
        {operation.fields.length > 0 ? (
          <table>
            <thead>
              <tr>
                <th scope="col">{label('ui.trafficContract.field')}</th>
                <th scope="col">{label('ui.trafficContract.place')}</th>
                <th scope="col">{label('ui.trafficContract.presence')}</th>
                <th scope="col">{label('ui.trafficContract.types')}</th>
              </tr>
            </thead>
            <tbody>
              {operation.fields.map(field => (
                <tr key={field.key} data-field={field.key}>
                  <td><code>{field.path}</code></td>
                  <td>{field.place}</td>
                  <td className="presence">{field.presence}</td>
                  <td>
                    {field.conflict
                      ? <span className="conflict">{field.conflict}</span>
                      : <span className="types">{field.types}</span>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : null}
      </article>
    ))}
    {preview.toConfirm.length > 0 ? (
      <>
        <p className="caption">{label('ui.trafficContract.toConfirm')}</p>
        <ul id="traffic-contract-to-confirm">
          {preview.toConfirm.map(pattern => (
            <li key={pattern.key}><code>{pattern.text}</code> · {pattern.calls}</li>
          ))}
        </ul>
      </>
    ) : null}
    {preview.leftOut ? <p className="status">{preview.leftOut}</p> : null}
    {preview.unread.length > 0 ? (
      <ul id="traffic-contract-unread" className="unread">
        {preview.unread.map(omission => (
          <li key={omission.kind} data-unread={omission.kind}>{omission.text}</li>
        ))}
      </ul>
    ) : null}
    <p className="caption">{label('ui.trafficContract.checks')}</p>
    <ul id="traffic-contract-checks" className="checks">
      {preview.checks.map(check => (
        <li key={check.check} data-check={check.check} className={check.outcome}>
          <span>{check.name}</span> <strong>{check.result}</strong>
          {' '}{check.findings.map((finding, index) => <span key={index} className="finding">{finding}</span>)}
        </li>
      ))}
    </ul>
    <p className="caption">{label('ui.trafficContract.document')}</p>
    <pre id="traffic-contract-document" className="command">{preview.document}</pre>
  </section>
);
