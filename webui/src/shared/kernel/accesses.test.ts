import { describe, expect, it } from 'vitest';
import { accessText } from './accesses';

const label = (key: string, ...parameters: unknown[]) => {
  const name = key.replace('ui.operations.access.', '');
  return name === 'or' || name === 'and' ? ` ${name} ` : [name, ...parameters].join(':');
};
const text = (...security: string[]) => accessText(label, { security });

describe('accessText', () => {
  it('names each kind of access, and as written one it has no word for', () => {
    expect([text('http Bearer'), text('http basic'), text('oauth2'), text('openIdConnect'), text('mutualTLS')])
      .toEqual(['bearer:Bearer', 'basic:basic', 'oauth2', 'openIdConnect', 'mutualTLS']);
    expect([text('http digest'), text('apiKey header X-Api-Key'), text('apiKey query key'), text('apiKey cookie sid'), text('undefined Partner access')])
      .toEqual(['http:digest', 'key.header:X-Api-Key', 'key.query:key', 'key.cookie:sid', 'undefined:Partner access']);
    expect([text('userPassword'), text('X509'), text('scramSha512'), text('gssapi'), text('apiKey user'), text('apiKey password')])
      .toEqual(['userPassword', 'X509', 'scramSha512', 'gssapi', 'key.user:', 'key.password:']);
    expect([text('apiKey'), text('magic wand')]).toEqual(['apiKey', 'magic wand']);
  });

  it('joins a choice, the accesses asked for together, and that none is needed', () => {
    expect(text('oauth2', 'apiKey header A + openIdConnect')).toBe('oauth2 or key.header:A and openIdConnect');
    expect(accessText(label, { security: ['oauth2'], securityOptional: true })).toBe('oauth2 or noneOf');
  });

  it('tells no authentication from one not known yet, and says nothing of an operation that never has one', () => {
    expect(text()).toBe('none');
    expect(accessText(label, { security: null, responses: ['200'] })).toBe('unknown');
    expect(accessText(label, {})).toBeNull();
  });
});
