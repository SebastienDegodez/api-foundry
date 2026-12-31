// The ViewModel of the page « La CLI de vos API » (FR-501, FR-502): the API and the operation chosen, the command that
// calls the operation on the mock of its API, copied as it is, and the answer it prints. The page opens on an API and an
// operation with reviewed examples. A second command describes the operation as JSON, and a third writes the sheets of the API for an agent. A refusal is shown by the shell; an answer is dropped when it is no longer the one asked
// for (another API, another operation, a new gateway, or the end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { ApiPage, CatalogueApi, OperationPage } from '../../../shared/kernel/foundry';
import { namedOperations } from '../../../shared/kernel/apiFacts';
import { agentDocCommand, firstApi } from '../../../shared/kernel/cliCommands';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { CliGateway } from '../../application/CliGateway';
import { benefits, callExample, exitCodes, origins, outputs, readApi, readCallableApis, readOperation, schemaCommand, type CallExample, type Fact, type MyApis } from '../../application/cli';

export type CliViewModelInput = {
  api: CliGateway;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Back to the page « Connecter un agent », which leads here.
  onAgents: () => void;
  // To « Mes jetons », where the person creates the token of the command line.
  onTokens: () => void;
  // Writes the command where the person pastes it; the browser's clipboard by default.
  copyText?: (text: string) => Promise<void>;
};

// The call shown: « loading » until the operation is read, « unread » when Foundry refused to give it (the shell shows why);
// null when the catalogue holds no example to write it from.
export type CliCall = 'loading' | 'unread' | CallExample | null;

// The command last copied: the call, the description of the operation, or the sheets of the API.
export type Copied = 'call' | 'schema' | 'agentDoc' | null;

export type CliViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // Null until the catalogue is read.
  apis: string[] | null;
  chosenApi: string | null;
  chooseApi: (name: string) => void;
  operations: string[];
  chosenOperation: string | null;
  chooseOperation: (name: string) => void;
  call: CliCall;
  // The command that describes the operation chosen; null until one is.
  schema: string | null;
  // The command that writes the sheets of the API chosen (P5.4); null until one is.
  agentDoc: string | null;
  copied: Copied;
  copy: () => void;
  copySchema: () => void;
  copyAgentDoc: () => void;
  benefits: Fact[];
  outputs: Fact[];
  exitCodes: Fact[];
  origins: Fact[];
  onAgents: () => void;
  onTokens: () => void;
};

// An operation read, with the names it was asked by.
type Reading = { api: string; name: string; operation: OperationPage | null };

const clipboard = (text: string) => navigator.clipboard.writeText(text);

export function useCliViewModel({ api, labels, onRefusal, onAgents, onTokens, copyText = clipboard }: CliViewModelInput): CliViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((error: unknown) => {
    setRefused(true);
    onRefusal(refusalOf(error));
  });
  const [apis, setApis] = useState<CatalogueApi[] | null>(null);
  const [mine, setMine] = useState<MyApis | null>(null);
  const [chosenApi, setChosenApi] = useState<string | null>(null);
  const [page, setPage] = useState<ApiPage | null>(null);
  const [chosenOperation, setChosenOperation] = useState<string | null>(null);
  const [reading, setReading] = useState<Reading | null>(null);
  const [refused, setRefused] = useState(false);
  const [copied, setCopied] = useState<Copied>(null);
  // The call shown now: a copy that ends after another one is chosen says nothing.
  const showing = useRef(0);

  useEffect(() => {
    let current = true;
    setRefused(false);
    setApis(null);
    setMine(null);
    setChosenApi(null);
    readCallableApis(api).then(found => {
      if (current) {
        setApis(found.apis);
        setMine(found.mine);
        setChosenApi(firstApi(found.apis));
      }
    }, error => current && reportRefusal(error));
    return () => {
      current = false;
    };
  }, [api]);

  useEffect(() => {
    let current = true;
    setRefused(false);
    setPage(null);
    setChosenOperation(null);
    if (chosenApi) {
      readApi(api, chosenApi).then(found => {
        if (current) {
          setPage(found.page);
          setChosenOperation(found.operation);
        }
      }, error => current && reportRefusal(error));
    }
    return () => {
      current = false;
    };
  }, [api, chosenApi]);

  useEffect(() => {
    let current = true;
    setRefused(false);
    showing.current++;
    setReading(null);
    setCopied(null);
    if (chosenApi && chosenOperation) {
      readOperation(api, chosenApi, chosenOperation).then(found => {
        if (current) {
          setReading({ api: chosenApi, name: chosenOperation, operation: found });
        }
      }, error => current && reportRefusal(error));
    }
    return () => {
      current = false;
      showing.current++;
    };
  }, [api, chosenApi, chosenOperation]);

  // Nothing is left to read once the catalogue has no API, or the API no operation the command line names.
  const nothingToRead = (apis !== null && chosenApi === null) || (page !== null && chosenOperation === null);
  const read = reading && reading.api === chosenApi && reading.name === chosenOperation ? reading : null;
  const waiting: CliCall = refused ? 'unread' : 'loading';
  const call: CliCall = read || nothingToRead ? callExample(chosenApi ?? '', read?.operation ?? null) : waiting;
  const schema = chosenApi && chosenOperation ? schemaCommand(chosenApi, chosenOperation) : null;
  const agentDoc = chosenApi ? agentDocCommand(chosenApi) : null;
  const copyCommand = (command: string, which: Copied) => {
    const thisCall = showing.current;
    copyText(command).then(() => thisCall === showing.current && setCopied(which), error => onRefusal(refusalOf(error)));
  };
  return {
    label,
    apis: apis && apis.map(found => found.name),
    chosenApi,
    chooseApi: setChosenApi,
    operations: namedOperations(page),
    chosenOperation,
    chooseOperation: setChosenOperation,
    call,
    schema,
    agentDoc,
    copied,
    copy: () => {
      if (call && typeof call === 'object') {
        copyCommand(call.command, 'call');
      }
    },
    copySchema: () => {
      if (schema) {
        copyCommand(schema, 'schema');
      }
    },
    copyAgentDoc: () => {
      if (agentDoc) {
        copyCommand(agentDoc, 'agentDoc');
      }
    },
    benefits: benefits(label),
    outputs: outputs(label),
    exitCodes: exitCodes(label),
    origins: origins(label, mine),
    onAgents,
    onTokens
  };
}
