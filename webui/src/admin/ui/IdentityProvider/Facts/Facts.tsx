export type FactsProps = { facts: { term: string; value: string }[] };

// What is read of the provider or of the person, each fact beside its name.
export const Facts = ({ facts }: FactsProps) => (
  <dl>
    {facts.map(({ term, value }) => <div key={term}><dt>{term}</dt><dd>{value}</dd></div>)}
  </dl>
);
