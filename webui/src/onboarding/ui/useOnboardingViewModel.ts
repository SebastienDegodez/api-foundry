// The ViewModel of the first launch of a stand-alone team space (PRD E5.6, §19 Premier lancement): its header, the space
// (step 1), its contracts (2), the delivery (3), Microcks (4), the traffic (5), the AI (6) and what changes with and
// without Microcks. Foundry counts the contract files and records the choices; this screen holds no rule. The choices
// start from what an earlier first launch recorded, read once when the screen opens.
// A count is asked when the person commits a field (as the browser's change event: on leaving it, or on Enter) and is
// dropped when another was asked since, or the screen ended.
import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import type { OnboardingGateway } from '../application/OnboardingGateway';
import type { TeamSetup } from '../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../shared/kernel/labels';
import { CAPABILITIES, CONTRACT_FILES, FORGES, capabilityParts, collectorConfig, contractsQuery, setupChoices, type MicrocksDecision,
  type TextPart } from '../application/setup';

export type OnboardingViewModelInput = {
  api: OnboardingGateway;
  labels: Labels;
  // What the team space recorded, read by the shell (GET /api/team-space/setup); null when it could not be read.
  setup: TeamSetup | null;
  // The team space as the page writes it, its name with its identifier (A2.2).
  written?: (teamSpace: string) => string;
  onFinished: (recorded: TeamSetup) => void;
  onSkip: () => void;
  onRefusal: (refusal: Refusal | null) => void;
  // The page's address, whose host the Collector exports to.
  location?: Pick<Location, 'protocol' | 'hostname'>;
};

// A text field: its value as typed, and the commit that asks Foundry again.
type Field = { value: string; setValue: (value: string) => void; commit: () => void };

export type OnboardingViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  skip: () => void;
  finish: () => void;
  // Why the person may not run the first launch again; null when they may, or when it is still to run.
  missingRight: string | null;
  // Step 1.
  spaceName: string;
  // Step 2.
  contracts: {
    forge: { value: string; options: { value: string; text: string }[]; choose: (forge: string) => void };
    repository: Field & { placeholder: string };
    files: Field;
    found: { text: string; some: boolean } | null;
    truncated: string | null;
  };
  // Step 3.
  delivery: {
    value: string;
    choose: (delivery: string) => void;
    pullRequests: { text: string; hint: string };
    install: string | null;
    askAdministrator: boolean;
  };
  // Step 4.
  microcks: {
    url: { value: string; setValue: (value: string) => void };
    account: { value: string; setValue: (value: string) => void };
    connect: () => void;
    skip: () => void;
    connected: string | null;
  };
  // Step 5.
  traffic: { collector: string; skip: () => void; skipped: boolean };
  // What changes with and without Microcks, the names each cell cites as code.
  capabilities: { key: string; name: string; without: TextPart[]; with: TextPart[]; muted: boolean }[];
};

export const useOnboardingViewModel = ({
  api, labels, setup, written = id => id, onFinished, onSkip, onRefusal, location = window.location
}: OnboardingViewModelInput): OnboardingViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const notify = useRef({ onFinished, onSkip, onRefusal });
  useLayoutEffect(() => {
    notify.current = { onFinished, onSkip, onRefusal };
  }, [onFinished, onSkip, onRefusal]);

  const [forge, setForge] = useState(setup?.forge ?? 'github');
  const [repository, setRepository] = useState(setup?.repository ?? '');
  const [contractFiles, setContractFiles] = useState(setup?.contractFiles ?? CONTRACT_FILES);
  const [found, setFound] = useState<number | null>(null);
  const [truncated, setTruncated] = useState(false);
  const [delivery, setDelivery] = useState(setup?.delivery ?? 'pull-requests');
  const [microcks, setMicrocks] = useState<MicrocksDecision>(setup?.microcksUrl ? 'connected' : 'undecided');
  const [microcksUrl, setMicrocksUrl] = useState(setup?.microcksUrl ?? '');
  const [serviceAccount, setServiceAccount] = useState('foundry-reader');
  const [trafficSkipped, setTrafficSkipped] = useState(false);

  // The count asked last: an earlier one answering late, or one answering after the screen ended, is dropped.
  const counting = useRef(0);
  // What the last commit counted, so that leaving a field unchanged asks nothing, as the change event.
  const counted = useRef({ forge, repository, contractFiles });
  useEffect(() => () => {
    counting.current++;
  }, []);

  const refuse = (error: unknown) => notify.current.onRefusal(refusalOf(error));

  const countContracts = (asked: { forge: string; repository: string; contractFiles: string }) => {
    const { current } = counted;
    if (asked.forge === current.forge && asked.repository === current.repository && asked.contractFiles === current.contractFiles) {
      return;
    }
    counted.current = asked;
    const mine = ++counting.current;
    setFound(null);
    setTruncated(false);
    const query = contractsQuery(asked.repository, asked.contractFiles, asked.forge);
    if (!query) {
      return;
    }
    api.repositoryContracts(query).then(
      answer => {
        if (mine === counting.current) {
          setFound(answer.count);
          setTruncated(answer.truncated === true);
          notify.current.onRefusal(null);
        }
      },
      (error: unknown) => mine === counting.current && refuse(error)
    );
  };

  const finish = () => {
    api.setUpTeamSpace(setupChoices({ forge, repository, contractFiles, delivery, microcks, microcksUrl, serviceAccount })).then(
      recorded => {
        notify.current.onRefusal(null);
        notify.current.onFinished(recorded);
      },
      refuse
    );
  };

  const connect = () => {
    if (microcksUrl.trim() && serviceAccount.trim()) {
      setMicrocks('connected');
    }
  };

  const forgeName = (named: string) => label(`ui.setup.forge.${named}`);
  const onGitHub = forge === 'github';
  const pullRequests = delivery === 'pull-requests';
  return {
    label,
    skip: () => notify.current.onSkip(),
    finish,
    missingRight: setup && !setup.firstLaunch && !setup.manageable ? label('ui.settings.missing', written(setup.teamSpace)) : null,
    spaceName: setup?.teamSpace ? written(setup.teamSpace) : '',
    contracts: {
      forge: {
        value: forge,
        options: FORGES.map(each => ({ value: each, text: forgeName(each) })),
        choose: chosen => {
          setForge(chosen);
          countContracts({ forge: chosen, repository, contractFiles });
        }
      },
      repository: {
        value: repository,
        setValue: setRepository,
        commit: () => countContracts({ forge, repository, contractFiles }),
        placeholder: forge === 'azure-devops' ? 'contoso/Payments/order-api' : 'payments/order-api'
      },
      files: {
        value: contractFiles,
        setValue: setContractFiles,
        commit: () => countContracts({ forge, repository, contractFiles })
      },
      found: found === null ? null : {
        text: found > 0 ? label('ui.setup.contracts.found', found) : label('ui.setup.contracts.none'),
        some: found > 0
      },
      truncated: truncated ? label('ui.setup.contracts.truncated', forgeName(forge)) : null
    },
    delivery: {
      value: delivery,
      choose: setDelivery,
      pullRequests: {
        text: label('ui.setup.delivery.pullRequests', forgeName(forge)),
        hint: label(onGitHub ? 'ui.setup.delivery.pullRequests.hint' : 'ui.setup.delivery.pullRequests.token')
      },
      // On Azure DevOps, Foundry opens pull requests with the token an administrator configured.
      install: pullRequests && onGitHub ? setup?.gitHubAppInstallation ?? null : null,
      askAdministrator: pullRequests && onGitHub && !setup?.gitHubAppInstallation
    },
    microcks: {
      url: { value: microcksUrl, setValue: setMicrocksUrl },
      account: { value: serviceAccount, setValue: setServiceAccount },
      connect,
      skip: () => setMicrocks('skipped'),
      connected: microcks === 'connected' ? label('ui.setup.microcks.connected', microcksUrl.trim()) : null
    },
    traffic: {
      collector: collectorConfig(location, label('ui.setup.traffic.token')),
      skip: () => setTrafficSkipped(true),
      skipped: trafficSkipped
    },
    capabilities: CAPABILITIES.map(capability => ({
      key: capability,
      name: label(`ui.setup.compare.${capability}`),
      without: capabilityParts(labels, `${capability}.without`),
      with: capabilityParts(labels, `${capability}.with`),
      muted: capability === 'mocks'
    }))
  };
};
