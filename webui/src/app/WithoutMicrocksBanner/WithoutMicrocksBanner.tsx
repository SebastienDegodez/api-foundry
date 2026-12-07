import type { Label } from '../../shared/application/labels';

export type WithoutMicrocksBannerProps = {
  label: Label;
  onConnect: () => void;
};

// The banner of a team space that runs without Microcks, with the link that opens its connection.
export const WithoutMicrocksBanner = ({ label, onConnect }: WithoutMicrocksBannerProps) => (
  <p id="without-microcks" className="banner" role="status">
    <strong>{label('ui.banner.withoutMicrocks.title')}</strong>
    <span>{label('ui.banner.withoutMicrocks.text')}</span>
    <a href="#connect-microcks" onClick={event => { event.preventDefault(); onConnect(); }}>
      {label('ui.banner.withoutMicrocks.connect')}</a>
  </p>
);
