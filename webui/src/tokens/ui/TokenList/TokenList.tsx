import type { Label } from '../../../shared/kernel/labels';
import type { TokensViewModel } from '../useTokensViewModel/useTokensViewModel';
import './TokenList.css';

export type TokenListProps = { label: Label; list: NonNullable<TokensViewModel['list']> };

// The tokens of the person: what each is for and its last day, never the token; then when their groups were last read.
export const TokenList = ({ label, list }: TokenListProps) => (
  <section className="card token-list" aria-labelledby="tokens-list-title">
    <h3 id="tokens-list-title">{label('ui.tokens.list')}</h3>
    {list.rows.length === 0 ? <p>{label('ui.tokens.none')}</p> : (
      <div className="scroll">
        <table aria-labelledby="tokens-list-title">
          <thead>
            <tr>
              <th scope="col">{label('ui.tokens.name')}</th>
              <th scope="col">{label('ui.tokens.space')}</th>
              <th scope="col">{label('ui.tokens.permission')}</th>
              <th scope="col">{label('ui.tokens.lastDay')}</th>
            </tr>
          </thead>
          <tbody>
            {list.rows.map(row => (
              <tr key={row.id}>
                <th scope="row">{row.name}</th>
                <td>{row.space}</td>
                <td>{row.permission}</td>
                <td>{row.lastDay}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    )}
    {list.groupsRead ? <p className="hint">{list.groupsRead}</p> : null}
  </section>
);
