import { describe, expect, it } from 'vitest';
import { aiGenerated, pullRequestUnavailable, tally } from './review';

describe('the decisions of a reviewed proposal', () => {
  it('counts the accepted, rejected and pending items of the delivery bar', () => {
    expect(tally([{ decision: 'accepted' }, { decision: 'rejected' }, { decision: 'pending' }]))
      .toEqual({ accepted: 1, rejected: 1, withdrawn: 0, pending: 1 });
  });

  it('counts an example the team rule accepted as accepted', () => {
    expect(tally([{ decision: 'automatically_accepted' }, { decision: 'accepted' }, { decision: 'pending' }]))
      .toEqual({ accepted: 2, rejected: 0, withdrawn: 0, pending: 1 });
  });

  it('counts a withdrawn example apart, neither accepted nor pending', () => {
    expect(tally([{ decision: 'withdrawn' }, { decision: 'automatically_accepted' }]))
      .toEqual({ accepted: 1, rejected: 0, withdrawn: 1, pending: 0 });
  });

  it('flags an item holding a value an AI filled, and only it', () => {
    expect(aiGenerated({ values: [{ kind: 'contract' }, { kind: 'ai' }] })).toBe(true);
    expect(aiGenerated({ values: [{ kind: 'generator' }, { kind: 'dictionary' }] })).toBe(false);
    expect(aiGenerated({ values: [] })).toBe(false);
  });
});

describe('the delivery bar (zone 6)', () => {
  const target = [{ forge: 'github', name: 'payments/order-api' }];

  it('offers the pull request once an example is accepted and a repository is named', () => {
    expect(pullRequestUnavailable({ accepted: 1 }, target)).toBeNull();
  });

  it('offers only the ZIP without an accepted example', () => {
    expect(pullRequestUnavailable({ accepted: 0 }, target)).toBe('ui.review.pullRequest.noAccepted');
  });

  it('says so when the team space names no repository', () => {
    expect(pullRequestUnavailable({ accepted: 2 }, [])).toBe('ui.review.pullRequest.noRepository');
  });
});
