export function isGradeCategory(categoryKey: string): boolean {
  const names = categoryKey.replace(/([a-z])([A-Z])/g, '$1_$2').toLowerCase().split(/[^\p{L}\p{N}]+/u);
  return names.includes('grade') || names.includes('грейд');
}
