import type { PartnerCatalogue } from '../../../shared/kernel/foundry';
import type { Labels, Refusal } from '../../../shared/kernel/labels';
import type { PartnerPortalGateway } from '../../application/PartnersGateway';
import type { PartnerPage } from '../../application/partners';
import { PartnerApiScreen } from '../PartnerApiScreen/PartnerApiScreen';
import { PartnerChangesScreen } from '../PartnerChangesScreen/PartnerChangesScreen';
import { PartnerCatalogueScreen } from '../PartnerCatalogueScreen/PartnerCatalogueScreen';
import { PartnerToolsScreen } from '../PartnerToolsScreen/PartnerToolsScreen';
import { PartnerOperationScreen } from '../PartnerOperationScreen/PartnerOperationScreen';

export type PartnerPortalScreenProps = {
  api: PartnerPortalGateway;
  catalogue: PartnerCatalogue;
  labels: Labels;
  // The page open, an API « #partners/<name> », one of its operations « #partners/<name>/<operation> » or its breaking changes
  // « #partner-changes/<name> », or « Vos outils » « #partner-tools/<name>/<operation> »; none on the portal itself.
  opened: PartnerPage | null;
  onRefusal: (refusal: Refusal | null) => void;
};

// The « Portail partenaires »: the page of the operation, of the breaking changes or of the API opened, a new screen for each, or the APIs open to
// the company.
export const PartnerPortalScreen = ({ api, catalogue, labels, opened, onRefusal }: PartnerPortalScreenProps) => {
  if (opened === null) {
    return <PartnerCatalogueScreen api={api} catalogue={catalogue} labels={labels} onRefusal={onRefusal} />;
  }
  if (opened.changes) {
    return <PartnerChangesScreen key={opened.api} api={api} name={opened.api} labels={labels} onRefusal={onRefusal} />;
  }
  if (opened.tools) {
    return <PartnerToolsScreen key={`${opened.api}/${opened.operation}`} api={api} name={opened.api} operation={opened.operation} labels={labels} onRefusal={onRefusal} />;
  }
  return opened.operation === null
    ? <PartnerApiScreen key={opened.api} api={api} name={opened.api} labels={labels} onRefusal={onRefusal} />
    : <PartnerOperationScreen key={`${opened.api}/${opened.operation}`} api={api} name={opened.api} operation={opened.operation} labels={labels} onRefusal={onRefusal} />;
};
