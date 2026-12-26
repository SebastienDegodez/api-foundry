// The page « Mes jetons » (A6.1, A6.3): the form that creates a token, the token itself once created, then the tokens of the
// person, never the token again.
import { CreatedToken } from '../CreatedToken/CreatedToken';
import { TokenForm } from '../TokenForm/TokenForm';
import { TokenList } from '../TokenList/TokenList';
import type { TokensViewModel } from '../useTokensViewModel/useTokensViewModel';
import './TokensView.css';

export type TokensViewProps = { viewModel: TokensViewModel };

export const TokensView = ({ viewModel: { label, form, created, list } }: TokensViewProps) => (
  <section id="tokens" aria-labelledby="tokens-title">
    <h2 id="tokens-title">{label('ui.tokens.title')}</h2>
    <p className="lead">{label('ui.tokens.intro')}</p>
    {form ? <TokenForm label={label} form={form} /> : <p className="card">{label('ui.tokens.noSpace')}</p>}
    {created ? <CreatedToken label={label} created={created} /> : null}
    {list ? <TokenList label={label} list={list} /> : null}
  </section>
);
