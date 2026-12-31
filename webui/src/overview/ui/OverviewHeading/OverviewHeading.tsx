export type OverviewHeadingProps = { title: string; subtitle: string };

// The heading of the Overview: its title, and whose work it is about.
export const OverviewHeading = ({ title, subtitle }: OverviewHeadingProps) => (
  <header className="heading">
    <h2>{title}</h2>
    <p>{subtitle}</p>
  </header>
);
