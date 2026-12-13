import assert from 'node:assert/strict';
import test from 'node:test';
import { formatKpi } from './format-kpi.ts';

test('formatKpi groups thousands without rounding or changing the fractional digits', () => {
  assert.equal(formatKpi('0'), '0');
  assert.equal(formatKpi('999'), '999');
  assert.equal(formatKpi('1000'), '1.000');
  assert.equal(formatKpi('1234567.89'), '1.234.567,89');
  assert.equal(formatKpi('-12500.0040'), '-12.500,0040');
  assert.equal(formatKpi('99999999999999999999'), '99.999.999.999.999.999.999');
  assert.equal(formatKpi('2.51e-7'), '2,51e-7');
  assert.equal(formatKpi(null), '—');
});
