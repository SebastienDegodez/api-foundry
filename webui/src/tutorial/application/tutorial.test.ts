import { describe, expect, it } from 'vitest';
import { allSteps, clamped, journeys, pageTour, reachable, tourOf } from './tutorial';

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

  it('has no tour for a screen it does not know', () => {
    expect(pageTour('admin')).toBeNull();
  });
});

describe('journeys', () => {
  it('offers the main journeys, discovery first', () => {
    expect(journeys(true).map(tour => tour.id)).toEqual(['discover', 'deliver', 'traffic', 'fromTraffic', 'audit', 'workflows', 'setup']);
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
