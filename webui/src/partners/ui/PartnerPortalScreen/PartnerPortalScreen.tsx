import type { PartnerCatalogue } from '../../../shared/kernel/foundry';
import type { Labels, Refusal } from '../../../shared/kernel/labels';
import type { PartnerPortalGateway } from '../../application/PartnersGateway';
import { PartnerApiScreen } from '../PartnerApiScreen/PartnerApiScreen';
import { PartnerCatalogueScreen } from '../PartnerCatalogueScreen/PartnerCatalogueScreen';

export type PartnerPortalScreenProps = {
  api: PartnerPortalGateway;
  catalogue: PartnerCatalogue;
  labels: Labels;
  // The API whose page is open, « #partners/<name> »; none on the portal itself.
  opened: string | null;
  onRefusal: (refusal: Refusal | null) => void;
};

// The « Portail partenaires »: the page of the API opened, a new screen for each, or the APIs open to the company.
export const PartnerPortalScreen = ({ api, catalogue, labels, opened, onRefusal }: PartnerPortalScreenProps) => opened === null
  ? <PartnerCatalogueScreen catalogue={catalogue} labels={labels} />
  : <PartnerApiScreen key={opened} api={api} name={opened} labels={labels} onRefusal={onRefusal} />;
