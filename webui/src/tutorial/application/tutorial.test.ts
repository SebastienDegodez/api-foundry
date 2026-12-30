import { resolve } from 'node:path';
import { describe, expect, it } from 'vitest';
import { messageFile } from '../../testing/messageFile';
import { allSteps, clamped, entryOf, holderOf, journeys, pageTour, reachable, tourOf } from './tutorial';

describe('pageTour', () => {
  it('walks the screen, then each of its zones down to its controls', () => {
    const tour = pageTour('generate');
    expect(tour?.kind).toBe('page');
    expect(tour?.steps.map(step => step.target).slice(0, 5)).toEqual([null, 'step-contract', 'microcks-filter', 'microcks-api', 'generation-needs-title']);
  });

  it('asks the person to click a button or to change a field on an interactive step', () => {
    const steps = pageTour('generate')?.steps ?? [];
    expect(steps.find(step => step.key === 'run')).toMatchObject({ target: 'generate', action: 'click' });
    expect(steps.find(step => step.key === 'techniques')).toMatchObject({ target: 'techniques', action: 'change' });
    expect(steps.find(step => step.key === 'needs')?.action).toBeNull();
  });

  it('walks each page of the portal in the order of its mock-up', () => {
    expect(pageTour('catalogue')?.steps.map(step => step.key)).toEqual(['about', 'search', 'toValidate', 'filters', 'refine', 'apis']);
    expect(pageTour('quality')?.steps.map(step => step.key)).toEqual(['about', 'reliability', 'apis']);
    expect(pageTour('changes')?.steps.map(step => step.key)).toEqual(['about', 'list']);
    expect(pageTour('agents')?.steps.map(step => step.key)).toEqual(['about', 'server', 'connect', 'access', 'also', 'tools', 'cli']);
    expect(pageTour('cli')?.steps.map(step => step.key)).toEqual(['about', 'choices', 'terminal', 'brings', 'output', 'exit', 'origin', 'token']);
    expect(pageTour('api')?.steps.map(step => step.key)).toEqual(['about', 'header', 'visibility', 'claim', 'tabs', 'menu', 'fields', 'consumers',
      'examples', 'card', 'mock', 'recette', 'agent', 'examplesTab', 'allExamples', 'sdkTab', 'sdk', 'sdkOrigin', 'sdkChecked', 'pipelines', 'changesTab',
      'subscription', 'comparison', 'impact', 'migrate', 'calendar', 'migrations', 'guides', 'qualityTab', 'score', 'contribution', 'audit', 'divergences', 'partnersTab',
      'partners', 'mocks', 'masks', 'journal']);
  });

  it('asks the person to open each tab of the page of an API, and opens it for a zone of a tab not shown', () => {
    const steps = pageTour('api')?.steps ?? [];
    expect(steps.find(step => step.key === 'changesTab')).toMatchObject({ target: 'api-tab-changes', action: 'click', reveal: null });
    expect(steps.find(step => step.key === 'impact')).toMatchObject({ target: 'changes-impact-0', action: null, reveal: 'api-tab-changes' });
    expect(steps.find(step => step.key === 'migrations')).toMatchObject({ target: 'api-calendar-migrations', reveal: 'api-tab-changes' });
    expect(steps.find(step => step.key === 'fields')?.reveal).toBe('api-tab-operations');
    expect(steps.find(step => step.key === 'menu')).toMatchObject({ target: 'api-operations-menu', action: 'click' });
  });

  it('walks « Quality »: its findings, what each kind of them opens, then the tab of the traffic it opens itself', () => {
    const steps = pageTour('audit')?.steps ?? [];
    expect(steps.map(step => step.key)).toEqual(['about', 'types', 'contracts', 'findings', 'fix', 'correction', 'differences', 'compatibility', 'declared', 'observed', 'whoIsRight',
      'coverageTab', 'coverage', 'counts', 'secondary', 'unmatched']);
    expect(steps.filter(step => step.reveal === 'quality-tab-coverage').map(step => step.key)).toEqual(['coverage', 'counts', 'secondary', 'unmatched']);
  });

  it('explains the team spaces and the assignments of the APIs of the Administration', () => {
    expect(pageTour('admin')?.steps.map(step => step.target)).toEqual([null, 'team-spaces-title', 'identity-provider-title', 'api-claims-title', 'api-assignments-title', 'api-deletions-title', 'trusted-forges-title', 'instance-pipelines-title', 'instance-tokens-title', 'instance-agents-title']);
  });

  it('explains how to join a space, and where its administrator answers', () => {
    expect(pageTour('join')?.steps.map(step => step.target)).toEqual([null, 'join-spaces-title']);
    expect(pageTour('rights')?.steps.map(step => step.target)).toEqual([null, 'join-requests-title', 'space-tokens-title']);
  });

  it('explains the personal tokens', () => {
    expect(pageTour('tokens')?.steps.map(step => step.target)).toEqual([null, 'tokens-create-title', 'tokens-list-title']);
  });

  it('has no tour for a screen it does not know', () => {
    expect(pageTour('unknown')).toBeNull();
  });
});

describe('journeys', () => {
  it('offers the main journeys, discovery first', () => {
    expect(journeys(true).map(tour => tour.id)).toEqual(['discover', 'portal', 'deliver', 'traffic', 'fromTraffic', 'audit', 'workflows', 'setup']);
  });

  it('follows a consumer through the portal: the catalogue, the page of an API, then the page for agents', () => {
    const portal = journeys(true).find(tour => tour.id === 'portal');
    expect([...new Set(portal?.steps.map(step => step.screen))]).toEqual(['catalogue', 'api', 'agents', 'cli']);
    expect(portal?.steps.map(step => `${step.screen}.${step.key}`)).toEqual(expect.arrayContaining(['api.menu', 'api.changesTab', 'api.impact', 'api.migrations', 'agents.connect']));
  });

  it('offers no journey of the portal inside a host page, which shows none of its pages', () => {
    expect(journeys(false).map(tour => tour.id)).not.toContain('portal');
    expect(journeys(false).every(tour => tour.steps.length > 0)).toBe(true);
  });

  it('crosses several screens: generating, then reviewing, then delivering', () => {
    const deliver = journeys(true).find(tour => tour.id === 'deliver');
    expect([...new Set(deliver?.steps.map(step => step.screen))]).toEqual(['generate', 'review', 'preview']);
  });

  it('leaves out the catalogue inside a host page', () => {
    const discover = journeys(false).find(tour => tour.id === 'discover');
    expect(discover?.steps.map(step => step.screen)).not.toContain('catalogue');
  });
});

describe('tourOf', () => {
  it('finds a page tour or a journey by its id', () => {
    expect(tourOf('page:audit', true)?.steps[0]?.screen).toBe('audit');
    expect(tourOf('traffic', true)?.title).toBe('ui.tutorial.journey.traffic.title');
    expect(tourOf('nothing', true)).toBeNull();
  });
});

describe('holderOf', () => {
  it('names the screen that holds the page of an API, and every other screen as itself', () => {
    expect(holderOf('api')).toBe('catalogue');
    expect(holderOf('agents')).toBe('agents');
    expect(holderOf('audit')).toBe('audit');
  });

  it('names where the person opens the page of an API: the cards of the catalogue', () => {
    expect(entryOf('api')).toBe('catalogue-apis');
    expect(entryOf('audit')).toBeNull();
  });
});

describe('reachable', () => {
  it('waits for a proposal before showing the Review or its Preview', () => {
    const review = pageTour('review')?.steps[0];
    expect(review && reachable(review, false)).toBe(false);
    expect(review && reachable(review, true)).toBe(true);
    const audit = pageTour('audit')?.steps[0];
    expect(audit && reachable(audit, false)).toBe(true);
  });
});

describe('clamped', () => {
  it('keeps a step inside the tour', () => {
    expect([clamped(-1, 4), clamped(2, 4), clamped(9, 4)]).toEqual([0, 2, 3]);
  });
});

describe('allSteps', () => {
  it('names the title and the onboarding text of each zone from its screen and zone', () => {
    expect(allSteps()).toContainEqual(expect.objectContaining({
      screen: 'audit', key: 'fix', title: 'ui.tutorial.step.audit.fix.title', text: 'ui.tutorial.step.audit.fix.text'
    }));
  });

  it('points every zone but the screen itself at its own element', () => {
    const byScreen = new Map<string, string[]>();
    for (const step of allSteps()) {
      expect(step.target === null).toBe(step.key === 'about');
      if (step.target) byScreen.set(step.screen, [...(byScreen.get(step.screen) ?? []), step.target]);
    }
    for (const targets of byScreen.values()) expect(new Set(targets).size).toBe(targets.length);
  });
});

describe('the labels of the tutorial', () => {
  const file = (name: string) => messageFile(resolve(process.cwd(), '..', `src/Foundry.Infrastructure/Resources/i18n/${name}`));
  const keys = [
    ...allSteps().flatMap(step => [step.title, step.text]),
    ...['catalogue', 'changes', 'agents', 'cli', 'api'].map(screen => pageTour(screen)?.title ?? ''),
    ...journeys(true).flatMap(tour => [tour.title, tour.summary]),
    'ui.tutorial.inside.api'
  ];

  it.each(['messages.properties', 'messages_fr.properties'])('are all written in %s', name => {
    const labels = file(name);
    expect(keys.filter(key => !labels[key])).toEqual([]);
  });
});
