import type { GenerateViewModel } from '../useGenerateViewModel';

export type ProtocolsTableProps = Pick<GenerateViewModel, 'label' | 'protocols'>;

// Zone 3 (E1.11): what Foundry generates for each protocol, from a contract and from traffic.
export const ProtocolsTable = ({ label, protocols }: ProtocolsTableProps) => (
  <section id="protocols" className="protocols" aria-labelledby="protocols-title">
    <h3 id="protocols-title">{label('ui.generate.protocols')}</h3>
    <p className="rule">{label('ui.generate.protocols.rule')}</p>
    <div className="card zone table-scroll">
      <table className="zone-table">
        <thead>
          <tr>
            <th scope="col">{label('ui.generate.protocols.protocol')}</th>
            <th scope="col">{label('ui.generate.protocols.contract')}</th>
            <th scope="col">{label('ui.generate.protocols.fromContract')}</th>
            <th scope="col">{label('ui.generate.protocols.fromTraffic')}</th>
            <th scope="col">{label('ui.generate.protocols.workflows')}</th>
            <th scope="col">{label('ui.generate.protocols.phase')}</th>
          </tr>
        </thead>
        <tbody>
          {protocols.map(row => (
            <tr key={row.protocol} data-protocol={row.tone}>
              <td className="protocol-cell">
                <span className={`protocol ${row.tone}`}>{row.protocol}</span> <code className="api">{row.api}</code>
              </td>
              <td>{row.contract}</td>
              {[row.fromContract, row.fromTraffic].map((capacity, index) => (
                <td key={index}>
                  <span className={capacity.yes ? 'yes' : 'aside'}>
                    {capacity.yes ? <><span aria-hidden="true">✓</span>{'\u00a0'}{capacity.text}</> : capacity.text}
                  </span>
                  {' '}{capacity.detail ? <span className="detail">{capacity.detail}</span> : null}
                </td>
              ))}
              <td>{row.workflows}</td>
              <td><span className={`phase${row.later ? ' later' : ''}`}>{row.phase}</span></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
    <p className="footnote">{label('ui.generate.protocols.mcp')}</p>
  </section>
);
