import { useMemo, useRef } from 'react';
import { httpFoundryApi } from '../adapters/httpFoundryApi';
import { bearerToken, type Session } from '../adapters/session';
import { OverviewScreen } from '../screens/overview/OverviewScreen';
import { refusalText } from '../usecases/labels';
import { useMessages } from './useMessages';

export type AppProps = {
  base: string;
  host: string;
  language: string;
  session?: Session | undefined;
};

// The composition root of the React tree: builds the HTTP adapter, loads the labels, shows the Overview for now.
export const App = ({ base, host, language, session }: AppProps) => {
  const languageNow = useRef(language);
  languageNow.current = language;
  const api = useMemo(
    () => httpFoundryApi({ base, language: () => languageNow.current, token: () => bearerToken(session, host) }),
    [base, host, session]
  );
  const speech = useMessages(api, language);

  return (
    <div className="foundry" lang={speech.language}>
      <header className="top-bar">
        <h1 className="brand">API Foundry</h1>
      </header>
      <main>
        <OverviewScreen api={api} labels={speech.labels} language={speech.language} />
        <p id="refusal" className="refusal" role="alert">{refusalText(speech.labels, speech.refusal)}</p>
      </main>
    </div>
  );
};
