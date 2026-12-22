import type { Fact } from '../../application/cli';

export type CliFactsProps = { id: string; title: string; facts: Fact[] };

// A side card of the page of the command line: its title, then one row per fact. Its style is the one of the page.
export const CliFacts = ({ id, title, facts }: CliFactsProps) => (
  <section className="card" aria-labelledby={id}>
    <h3 id={id}>{title}</h3>
    <dl>
      {facts.map(fact => (
        <div key={fact.name}>
          <dt>{fact.name}</dt>
          <dd>{fact.value}</dd>
        </div>
      ))}
    </dl>
  </section>
);
