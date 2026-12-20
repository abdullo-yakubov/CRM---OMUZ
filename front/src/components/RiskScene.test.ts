import { expect, test } from 'vitest'
import { hasWebGL } from './RiskScene'
test('hasWebGL is false without a GL context (jsdom) and does not throw', () => { expect(hasWebGL()).toBe(false) })
