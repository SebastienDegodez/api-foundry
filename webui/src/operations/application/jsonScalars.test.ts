import { describe, expect, it } from 'vitest';
import { indentedJson, jsonScalars } from './jsonScalars';

const read = (text: string) => jsonScalars(text)?.map(({ path, start, end }) => [path, text.slice(start, end)]);

describe('jsonScalars', () => {
  it('finds each value with its place, whatever the blanks, the escapes and the depth', () => {
    expect(read('{ "a" : 4990.00, "b": {"c d": "x\\"},[", "e": null},\n "lines": [ {"sku": "A1"}, {"sku": true}, [1e3] ], "empty": {}, "z": [] }')).toEqual([
      ['a', '4990.00'], ['b.c d', '"x\\"},["'], ['b.e', 'null'], ['lines[0].sku', '"A1"'], ['lines[1].sku', 'true'], ['lines[2][0]', '1e3']
    ]);
  });

  it('gives a lone value no place, and nothing of a text that is not JSON', () => {
    expect([read('"alone"'), read('[]'), read('{a:1}'), read('')]).toEqual([[['', '"alone"']], [], undefined, undefined]);
  });
});

describe('indentedJson', () => {
  it('writes one member a line, and leaves every value as it is written', () => {
    expect(indentedJson('{"a":4990.00,"b":[12345678901234567890,{"c":"x, {y}: \\"z\\""}],"d":{},"e":[]}'))
      .toBe('{\n  "a": 4990.00,\n  "b": [\n    12345678901234567890,\n    {\n      "c": "x, {y}: \\"z\\""\n    }\n  ],\n  "d": {},\n  "e": []\n}');
  });

  it('leaves a text that is not JSON as it is', () => {
    expect(indentedJson('{{ body }}')).toBe('{{ body }}');
  });
});
