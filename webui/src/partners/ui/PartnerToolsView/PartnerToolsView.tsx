// « Vos outils · refunds.create » (EP-006-S10, FR-601, FR-607): what the client is and how the command signs the person in, then for each
// language its logo, what Kiota and Foundry say of it, the command to copy and the packages of Kiota to add, and « Licence : Conditions partenaires
// Acme »; « Page introuvable » for an API or an operation not open as for one that exists nowhere. Every expression is a
// field of the ViewModel.
import { CopyCommand } from '../../../shared/CopyCommand/CopyCommand';
import { LanguageLogo } from '../../../shared/LanguageLogo/LanguageLogo';
import { LanguageMentions } from '../../../shared/LanguageMentions/LanguageMentions';
import type { PartnerToolsViewModel } from '../usePartnerToolsViewModel/usePartnerToolsViewModel';
import '../PartnerPortalView/PartnerPortalView.css';
import './PartnerToolsView.css';

export type PartnerToolsViewProps = { viewModel: PartnerToolsViewModel };

export const PartnerToolsView = ({ viewModel: vm }: PartnerToolsViewProps) => {
  if (vm.notFound) {
    return (
      <section id="partner-portal" aria-labelledby="partner-tools-title">
        <a className="back" href="#partners">{vm.label('ui.partnerPortal.back')}</a>
        <h2 id="partner-tools-title">{vm.label('ui.partnerPortal.notFound')}</h2>
      </section>
    );
  }
  if (!vm.page) {
    return null;
  }
  return (
    <section id="partner-portal" aria-labelledby="partner-tools-title">
      <a className="back" href={vm.page.back.href}>{vm.page.back.text}</a>
      <h2 id="partner-tools-title">{vm.page.title}</h2>
      <p className="intro">{vm.page.intro}</p>
      <p>{vm.page.signIn}</p>
      {vm.page.tools.map(tool => (
        <section key={tool.language} aria-labelledby={`partner-tool-${tool.language}`}>
          <div className="tool-language">
            <LanguageLogo language={tool.language} size={32} />
            <div>
              <h3 id={`partner-tool-${tool.language}`}>{tool.title}</h3>
              <LanguageMentions mentions={tool.mentions} />
            </div>
          </div>
          <CopyCommand command={tool.command} copyLabel={tool.copyLabel} onCopy={vm.copy} namedBy={`partner-tool-${tool.language}-command`}>
            <span id={`partner-tool-${tool.language}-command`} className="visually-hidden">{tool.commandName}</span>
          </CopyCommand>
          <h4 id={`partner-tool-${tool.language}-packages`}>{tool.packages.title}</h4>
          {tool.packages.install ? (
            <CopyCommand command={tool.packages.install} copyLabel={tool.copyInstallLabel} onCopy={vm.copy} namedBy={`partner-tool-${tool.language}-packages`} />
          ) : (
            <ul aria-labelledby={`partner-tool-${tool.language}-packages`}>
              {tool.packages.list.map(line => <li key={line}><code>{line}</code></li>)}
            </ul>
          )}
        </section>
      ))}
      <p className="copied" role="status">{vm.copied ? vm.label('ui.sdk.copied') : null}</p>
      {vm.page.license ? (
        <p className="license">
          {vm.page.license.href ? <a href={vm.page.license.href} rel="noopener noreferrer">{vm.page.license.text}</a> : vm.page.license.text}
        </p>
      ) : null}
    </section>
  );
};
