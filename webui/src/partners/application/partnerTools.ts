// « Vos outils » of the « Portail partenaires » (EP-006-S10, FR-601, FR-607, FR-401) as pure functions: for an API open to the company, or
// one of its operations, the command that generates its typed client in each language Kiota writes, what Kiota and
// Foundry say of that language, the packages of Kiota to add, and the licence of the contract. Foundry says which languages are
// offered; the page adds none.
import type { PartnerApiPage, PartnerClientGenerator } from '../../shared/kernel/foundry';
import { commandOf, mentionsOf, packagesOf, type ClientPackages, type LanguageMentions } from '../../shared/kernel/clientCommands';
import { labelOf, refusalOf, type Label, type Labels } from '../../shared/kernel/labels';
import type { PartnerPortalGateway } from './PartnersGateway';
import { apiHash, operationHash, pageNotFound } from './partners';

export type PartnerTools = { page: PartnerApiPage; generator: PartnerClientGenerator };

// The API and the generator; none for an API not open to the company, or for an operation its page does not list: unknown and
// masked alike.
export async function readPartnerTools(gateway: PartnerPortalGateway, name: string, operation: string | null): Promise<PartnerTools | null> {
  let page: PartnerApiPage;
  try {
    page = await gateway.partnerApi(name);
  } catch (error) {
    if (pageNotFound(refusalOf(error))) {
      return null;
    }
    throw error;
  }
  if (operation !== null && !page.operations.some(open => open.operation === operation)) {
    return null;
  }
  return { page, generator: await gateway.partnerClientGenerator() };
}

export type PartnerTool = {
  language: string;
  // « C# ».
  title: string;
  mentions: LanguageMentions;
  command: string;
  // The accessible names of the command and of its button: « Commande de génération (C#) », « Copier la commande (C#) ».
  commandName: string;
  copyLabel: string;
  packages: ClientPackages;
  // The accessible name of the button of the command that installs the packages.
  copyInstallLabel: string;
};

export type PartnerToolsPage = {
  title: string;
  intro: string;
  signIn: string;
  tools: PartnerTool[];
  // « Licence : Conditions partenaires Acme », and the address of its terms; none when the contract gives no licence.
  license: { text: string; href: string | null } | null;
  back: { href: string; text: string };
};

// The address of the terms, once more read as an untrusted text: only an https one is followed.
function httpsOnly(url: string | null): string | null {
  return url !== null && /^https:\/\//i.test(url) ? url : null;
}

export function partnerToolsPage(labels: Labels, { page, generator }: PartnerTools, operation: string | null): PartnerToolsPage {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  // An operation without operationId is named by its verb and path, which --ops does not read: its client is that of the API.
  const named = page.operations.find(open => open.operation === operation && open.operation !== open.key)?.operation;
  return {
    title: label('ui.partnerPortal.tools.title', operation ?? page.name),
    intro: named ? label('ui.partnerPortal.tools.operation', named, page.name) : label('ui.partnerPortal.tools.api', page.name),
    signIn: label('ui.partnerPortal.tools.signIn'),
    tools: generator.languages.map(found => {
      const title = label(`ui.sdk.code.${found.language}`);
      return {
        language: found.language,
        title,
        mentions: mentionsOf(label, found.maturity, found.proved),
        command: named ? commandOf(found.commands.operations, { api: page.name, operation: named }) : commandOf(found.commands.client, { api: page.name }),
        commandName: label('ui.partnerPortal.tools.of', label('ui.sdk.command'), title),
        copyLabel: label('ui.partnerPortal.tools.of', label('ui.sdk.copy'), title),
        packages: packagesOf(label, found),
        copyInstallLabel: label('ui.partnerPortal.tools.of', label('ui.sdk.copyInstall'), title)
      };
    }),
    license: page.license ? { text: label('ui.partnerPortal.tools.license', page.license.name), href: httpsOnly(page.license.url) } : null,
    back: operation === null
      ? { href: apiHash(page.name), text: label('ui.partnerPortal.backToApi', page.name) }
      : { href: operationHash(page.name, operation), text: label('ui.partnerPortal.backToApi', operation) }
  };
}
