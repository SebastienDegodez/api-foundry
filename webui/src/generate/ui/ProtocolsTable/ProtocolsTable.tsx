import type { GenerateViewModel } from '../useGenerateViewModel';

export type ProtocolsTableProps = Pick<GenerateViewModel, 'label' | 'protocols' | 'turnProtocolPage'>;

// Zone 3 (E1.11): each API Microcks serves on its own row, with its protocol and what Foundry builds for it, from a
// contract, from traffic and as a workflow; five rows a page.
export const ProtocolsTable = ({ label, protocols, turnProtocolPage }: ProtocolsTableProps) => (
  <section id="protocols" className="protocols" aria-labelledby="protocols-title">
    <h3 id="protocols-title">{label('ui.generate.protocols')}</h3>
    <p className="rule">{label('ui.generate.protocols.rule')}</p>
    <div className="card zone table-scroll">
      {protocols.rows.length > 0 ? (
        <table className="zone-table">
          <thead>
            <tr>
              <th scope="col">{label('ui.generate.protocols.apis')}</th>
              <th scope="col">{label('ui.generate.protocols.protocol')}</th>
              <th scope="col">{label('ui.generate.protocols.contract')}</th>
              <th scope="col">{label('ui.generate.protocols.fromContract')}</th>
              <th scope="col">{label('ui.generate.protocols.fromTraffic')}</th>
              <th scope="col">{label('ui.generate.protocols.workflow')}</th>
            </tr>
          </thead>
          <tbody>
            {protocols.rows.map(row => (
              <tr key={row.key} data-api={row.api} data-protocol={row.tone}>
                <td><code className="api">{row.api}</code></td>
                <td className="protocol-cell"><span className={`protocol ${row.tone}`}>{row.protocol}</span></td>
                <td>{row.contract}</td>
                {[row.fromContract, row.fromTraffic].map((capacity, index) => (
                  <td key={index}>
                    <span className={capacity.yes ? 'yes' : 'aside'}>
                      {capacity.yes ? <><span aria-hidden="true">✓</span>{' '}{capacity.text}</> : capacity.text}
                    </span>
                    {' '}{capacity.detail ? <span className="detail">{capacity.detail}</span> : null}
                  </td>
                ))}
                <td>
                  <span className={`workflow ${row.workflow.yes ? 'yes' : 'aside'}`}>
                    {row.workflow.yes ? <><span aria-hidden="true">✓</span>{' '}{row.workflow.text}</> : row.workflow.text}
                  </span>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      ) : <p className="no-api">{protocols.status}</p>}
      {protocols.paged ? (
        <div className="pager" role="group" aria-label={label('ui.generate.protocols.apis.pages')}>
          <button type="button" className="secondary small" disabled={!protocols.previous}
            onClick={() => turnProtocolPage(-1)}>{label('ui.generate.protocols.apis.previous')}</button>
          <span className="range">{protocols.range}</span>
          <button type="button" className="secondary small" disabled={!protocols.next}
            onClick={() => turnProtocolPage(1)}>{label('ui.generate.protocols.apis.next')}</button>
        </div>
      ) : null}
    </div>
    <p className="footnote">{label('ui.generate.protocols.mcp')}</p>
  </section>
);
