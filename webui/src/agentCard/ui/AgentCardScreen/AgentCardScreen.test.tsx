import { cleanup, render, screen, within } from '@testing-library/react';
import { resolve } from 'node:path';
import { afterEach, describe, expect, it } from 'vitest';
import type { AgentCard, ApiAgentCard } from '../../../shared/kernel/foundry';
import { messageFile } from '../../../testing/messageFile';
import { AgentCardScreen } from './AgentCardScreen';

afterEach(cleanup);

const labels = messageFile(resolve(process.cwd(), '../src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const owner = { kind: 'team' as const, teams: ['sinistres-team'] };
const card: AgentCard = {
  name: 'Agent sinistres', description: 'Déclare un sinistre.', version: '1.0.0', changedAt: '2026-12-20T12:00:00Z',
  skills: [{ id: 'declarer-un-sinistre', name: 'Déclarer un sinistre', description: 'Crée une déclaration. <b>', tags: ['sinistre', 'déclaration'] }],
  addresses: [{ url: 'https://sinistres.example.com/agent', protocol: 'JSONRPC', protocolVersion: '1.0' }],
  authentication: [{ name: 'entreprise', kind: 'openIdConnect', detail: 'https://login.example.com' }]
};
const shown = (changes: Partial<ApiAgentCard> = {}) => render(<AgentCardScreen agent={{ owner, card, refused: null, ...changes }} labels={labels} />);
const listed = (name: string) => within(screen.getByRole('list', { name })).getAllByRole('listitem').map(item => item.textContent);

describe('AgentCardScreen', () => {
  it('shows the agent, what it can do, where to reach it and how to prove who one is', () => {
    shown();
    const agent = screen.getByRole('article', { name: 'Agent sinistres' });
    expect(within(agent).getByRole('heading', { level: 3 }).textContent).toBe('Agent sinistres version 1.0.0');
    expect(within(agent).getByText('Déclaré par l\'équipe sinistres-team. Foundry vérifie la forme de la carte et n\'appelle jamais l\'agent. Carte modifiée le 2026-12-20.')).toBeTruthy();
    expect(listed('Ce qu\'il sait faire')).toEqual(['Déclarer un sinistre declarer-un-sinistreCrée une déclaration. <b>Mots-clés : sinistre, déclaration']);
    expect(listed('Où le joindre')).toEqual(['https://sinistres.example.com/agent JSONRPC, version 1.0']);
    expect(listed('Comment prouver qui on est')).toEqual(['entreprise OpenID Connect : https://login.example.com']);
    expect(screen.queryByRole('link')).toBeNull();
    expect(screen.queryByRole('region')).toBeNull();
  });

  it('says that a card asks for no authentication', () => {
    shown({ card: { ...card, authentication: [] } });
    expect(screen.getByText('La carte ne demande aucune authentification.')).toBeTruthy();
  });

  it('tells the owner team what to correct, above the last valid card, or alone when none was', () => {
    const refused = { file: 'agent-card.json', faults: [{ place: '3', expected: 'json' as const }] };
    shown({ refused });
    const told = within(screen.getByRole('region', { name: 'Carte non publiée : agent-card.json' }));
    expect(told.getByRole('listitem').textContent).toBe('Ligne 3 : ce fichier n\'est pas du JSON.');
    expect(told.getByText('La dernière carte valide reste affichée ci-dessous.')).toBeTruthy();
    cleanup();
    shown({ card: null, refused });
    expect(screen.getByText('Aucun agent n\'est affiché tant que la carte n\'est pas corrigée.')).toBeTruthy();
    expect(screen.queryByRole('article')).toBeNull();
  });

  it('has a sentence for everything Foundry expects and every means of authentication', () => {
    const expected = ['json', 'shorterFile', 'text', 'object', 'list', 'filledList', 'uniqueIdentifier', 'definedScheme'] as const;
    const kinds = ['apiKey', 'http', 'oauth2', 'openIdConnect', 'mutualTls', 'other'] as const;
    const { container } = shown({
      card: { ...card, authentication: kinds.map(kind => ({ name: kind, kind, detail: null })) }, refused: { file: 'agent-card.json', faults: expected.map(expectation => ({ place: 'skills', expected: expectation })) }
    });
    expect(container.textContent).not.toContain('ui.agent');
  });
});
