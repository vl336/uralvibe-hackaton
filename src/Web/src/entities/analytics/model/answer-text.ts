type ChartCaption = { chartSpec: { title: string } };

export function visibleAnswer(text: string, charts: readonly ChartCaption[] = []): string {
  const cleaned = text.replace(/(`{3,})[ \t]*recharts\b[\s\S]*?(?:\1|$)/gi, '').trim();
  if (cleaned) return cleaned;
  return charts.map(({ chartSpec }) => `График «${chartSpec.title}».`).join('\n');
}

export function streamingText(text: string): string {
  // SSE может разделить даже открывающую строку блока на несколько событий.
  const tail = text.slice(text.lastIndexOf('\n') + 1).trim();
  if (/^`{1,2}$/.test(tail) || (/^`{3,}/.test(tail) && 'recharts'.startsWith(tail.replace(/^`+\s*/, '').toLowerCase()))) {
    return visibleAnswer(text.slice(0, text.lastIndexOf('\n') + 1));
  }
  return visibleAnswer(text);
}
