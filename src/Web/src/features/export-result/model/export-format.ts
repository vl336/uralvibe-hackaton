export const exportFormats = {
  xlsx: 'Excel (.xlsx)',
  csv: 'CSV (.csv)',
  sql: 'SQL (.sql)',
};

export type ExportFormat = keyof typeof exportFormats;
