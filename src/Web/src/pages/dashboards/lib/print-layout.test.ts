import assert from 'node:assert/strict';
import test from 'node:test';
import { printColumnGroups, printPages } from './print-layout.ts';

function widget(id: string, x: number, y: number, h: number) {
  return { id, sourceId: id, title: id, x, y, w: 6, h };
}

test('печать сохраняет две колонки, отступы сетки и не меняет исходный черновик', () => {
  const draft = [widget('справа', 6, 0, 4), widget('слева', 0, 0, 3), widget('внизу', 6, 5, 3)];
  const original = structuredClone(draft);
  assert.deepEqual(printPages(draft), [[draft[1], draft[0], draft[2]]]);
  assert.deepEqual(draft, original);
});

test('строка переносится целиком, даже когда только последний виджет не помещается', () => {
  const first = widget('верх', 0, 0, 4);
  const left = widget('лево', 0, 4, 2);
  const right = widget('право', 6, 4, 5);
  assert.deepEqual(printPages([first, left, right]), [
    [first],
    [{ ...left, y: 0 }, { ...right, y: 0 }],
  ]);
});

test('очень высокий виджет и пустые ряды не создают пустых страниц', () => {
  const draft = [widget('А', 0, 3, 24), widget('Б', 0, 32, 4)];
  assert.deepEqual(printPages(draft), [
    [{ ...draft[0], y: 0, h: 8 }],
    [{ ...draft[1], y: 0 }],
  ]);
  assert.equal(draft[0].h, 24);
  assert.deepEqual(printPages([]), []);
});

test('все колонки широкой таблицы доступны, а первая повторяется в каждой части', () => {
  const columns = Array.from({ length: 19 }, (_, i) => String(i));
  const groups = printColumnGroups(columns);
  assert.ok(groups.every((part) => part.length <= 8 && part[0] === columns[0]));
  assert.deepEqual(groups.flatMap((part) => part.slice(1)), columns.slice(1));
  assert.deepEqual(printColumnGroups(['Отдел']), [['Отдел']]);
  assert.deepEqual(printColumnGroups([]), []);
});
