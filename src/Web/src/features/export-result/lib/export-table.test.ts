import assert from 'node:assert/strict';
import test from 'node:test';
import { createCsv } from './export-table.ts';

test('CSV сохраняет порядок колонок и все строки отсортированной выборки', async () => {
  const rows = Array.from({ length: 4000 }, (_, i) => ({ номер: 4000 - i, отдел: 'Продажи', скрыто: 1 }));
  const csv = createCsv(['отдел', 'номер'], rows);
  const bytes = new Uint8Array(await csv.arrayBuffer());
  assert.deepEqual([...bytes.slice(0, 3)], [0xef, 0xbb, 0xbf]);
  const lines = (await csv.text()).split('\r\n');
  assert.equal(lines.length, 4001);
  assert.equal(lines[0], 'отдел;номер');
  assert.equal(lines[1], 'Продажи;4000');
  assert.equal(lines.at(-1), 'Продажи;1');
});

test('CSV экранирует разделители, переносы, кавычки и текстовые формулы, сохраняя отрицательные числа', async () => {
  const csv = createCsv(['=имя', 'значение'], [
    { '=имя': 'Он сказал "да";\nпотом ушёл', значение: -23 },
    { '=имя': ' +1', значение: null },
    { '=имя': '@текст', значение: false },
  ]);
  assert.equal(await csv.text(), [
    "'=имя;значение",
    '"Он сказал ""да"";\nпотом ушёл";-23',
    "' +1;",
    "'@текст;false",
  ].join('\r\n'));
});
