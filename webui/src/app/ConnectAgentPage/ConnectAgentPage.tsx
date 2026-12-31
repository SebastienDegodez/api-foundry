import { ConnectAgentScreen } from '../../connecting/ui/ConnectAgentScreen/ConnectAgentScreen';
import type { FoundryApi } from '../../shared/infrastructure/FoundryApi';
import { labelOf } from '../../shared/kernel/labels';
import { AccountMenu } from '../AccountMenu/AccountMenu';
import { CONTENT } from '../SkipLink/SkipLink';
import { TopBar } from '../TopBar/TopBar';
import { useMessages } from '../useMessages';

export type ConnectAgentPageProps = { api: FoundryApi; language: string };

const leaveTo = (address: string) => window.location.assign(address);

// The page an agent sends its person to (A6.5), « #connect-agent », alone: nothing of the workspace is read nor shown.
export const ConnectAgentPage = ({ api, language }: ConnectAgentPageProps) => {
  const speech = useMessages(api, language);
  const label = (key: string, ...parameters: unknown[]) => labelOf(speech.labels, key, ...parameters);
  return (
    <div className="foundry standalone without-navigation" lang={speech.language}>
      {/* No team space in the bar: the person chooses one below. */}
      <TopBar standalone label={label} onHome={() => window.location.assign('/')} account={<AccountMenu label={label} language={language} />} />
      <main id={CONTENT} tabIndex={-1}>
        <ConnectAgentScreen api={api} labels={speech.labels} search={window.location.search} leaveTo={leaveTo} />
      </main>
    </div>
  );
};
