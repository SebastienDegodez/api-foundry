/**
 * Parses the TypeScript sources for ESLint. TypeScript 7 ships no JavaScript compiler API, so typescript-eslint cannot read
 * them: Babel parses them instead. Babel's scope analysis reads the key of a type member as a variable (`document` in
 * `{ document: string }`), so the scope is analysed again on the values alone, types left out.
 */
import { parseForESLint as parseWithBabel } from '@babel/eslint-parser'
import { analyze } from 'eslint-scope'

// The only part of a TypeScript node that is a value: the expression of `x as T`, `x satisfies T`, `x!`, `<T>x`.
const VALUE_KEY = 'expression'
const TYPE_KEYS = new Set([
  'typeAnnotation',
  'returnType',
  'typeParameters',
  'typeArguments',
  'superTypeParameters',
  'superTypeArguments',
  'implements',
  'predicate',
])

const valueKeys = (visitorKeys) =>
  Object.fromEntries(
    Object.entries(visitorKeys).map(([type, keys]) => [
      type,
      type.startsWith('TS') ? keys.filter((key) => key === VALUE_KEY) : keys.filter((key) => !TYPE_KEYS.has(key)),
    ]),
  )

export const parseForESLint = (code, options) => {
  const parsed = parseWithBabel(code, options)
  const scopeManager = analyze(parsed.ast, {
    ecmaVersion: 2022,
    sourceType: 'module',
    childVisitorKeys: valueKeys(parsed.visitorKeys),
    fallback: 'iteration',
  })
  return { ...parsed, scopeManager }
}
