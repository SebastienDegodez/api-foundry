import type { TokenRow } from '../application/personalTokens';
import type { Label } from '../kernel/labels';
import type { TokenRevocation } from '../useTokenRevocation/useTokenRevocation';
import './TokenTable.css';

export type TokenTableProps = {
  label: Label;
  // The title that names the table.
  labelledBy: string;
  rows: TokenRow[];
  // Whose each token is and its team space: left out where the page is about one person, or about one space.
  shows: { person: boolean; space: boolean };
  revocation: TokenRevocation;
};

// Personal tokens: what each is for, its last day, its last use, and its revocation, done or to do. Never the token.
export const TokenTable = ({ label, labelledBy, rows, shows, revocation }: TokenTableProps) => (
  <div className="token-table">
    <table aria-labelledby={labelledBy}>
      <thead>
        <tr>
          <th scope="col">{label('ui.tokens.name')}</th>
          {shows.person ? <th scope="col">{label('ui.tokens.person')}</th> : null}
          {shows.space ? <th scope="col">{label('ui.tokens.space')}</th> : null}
          <th scope="col">{label('ui.tokens.permission')}</th>
          <th scope="col">{label('ui.tokens.lastDay')}</th>
          <th scope="col">{label('ui.tokens.lastUse')}</th>
          <th scope="col">{label('ui.tokens.revocation')}</th>
        </tr>
      </thead>
      <tbody>
        {rows.map(row => (
          <tr key={row.id}>
            <th scope="row">{row.name}</th>
            {shows.person ? <td>{row.person}</td> : null}
            {shows.space ? <td>{row.space}</td> : null}
            <td>{row.permission}</td>
            <td>{row.lastDay}</td>
            <td>{row.lastUse}</td>
            <td>
              {row.revoked}
              {row.revoke ? (
                <button type="button" className="secondary small" ref={revocation.buttonNode(row.id)} aria-label={row.revoke}
                  onClick={() => revocation.ask(row)}>{label('ui.tokens.revoke')}</button>
              ) : null}
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  </div>
);
