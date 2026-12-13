import assert from 'node:assert/strict';
import test from 'node:test';
import { streamingText, visibleAnswer } from './answer-text.ts';

const block = '```recharts\n{"dataSetId":"id","chartSpec":{"type":"line"}}\n```';
const charts = [{ chartSpec: { title: 'Численность' } }, { chartSpec: { title: 'Грейды' } }];

test('StreamingHidesChartAtEveryBoundary', () => {
  for (let length = 1; length <= block.length; length++) {
    assert.equal(streamingText('До\n' + block.slice(0, length)), 'До');
    assert.equal(streamingText(block.slice(0, length)), '');
  }
  assert.equal(streamingText(block + '\nВывод\n' + block + '\nИтог'), 'Вывод\n\nИтог');
  assert.equal(streamingText('```sql\nSELECT 1\n```\n'), '```sql\nSELECT 1\n```');
});

test('ChartOnlyAnswerHasCaptions', () => {
  assert.equal(visibleAnswer(block + '\n' + block, charts), 'График «Численность».\nГрафик «Грейды».');
  assert.equal(visibleAnswer('Рост на 2%\n' + block, charts), 'Рост на 2%');
  assert.equal(visibleAnswer('| Показатель | Значение |'), '| Показатель | Значение |');
  assert.equal(visibleAnswer('До\n```` recharts\r\n{}\r\n````\nПосле'), 'До\n\nПосле');
});
