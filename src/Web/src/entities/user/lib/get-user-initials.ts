export function getUserInitials(name: string): string {
  const words = name.trim().split(/\s+/u).slice(0, 2);
  return words.map((word) => Array.from(word)[0] ?? '').join('').toLocaleUpperCase('ru');
}
