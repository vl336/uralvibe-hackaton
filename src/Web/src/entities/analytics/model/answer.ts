export function stripRechartsBlocks(text: string): string {
  return text.replace(/```recharts[\s\S]*?```/g, '').trim();
}
