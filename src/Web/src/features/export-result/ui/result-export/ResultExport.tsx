import { useId, useState, type SubmitEvent } from 'react';
import { exportFormats, type ExportFormat } from '../../model/export-format';
import styles from './ResultExport.module.css';

type ResultExportProps = {
  download?: (format: ExportFormat) => Promise<{ blob: Blob; filename: string }>;
};

export function ResultExport({ download }: ResultExportProps) {
  const statusId = useId();
  const [isDownloading, setIsDownloading] = useState(false);
  const [error, setError] = useState('');

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!download || isDownloading) return;

    const format = new FormData(event.currentTarget).get('format');
    if (format !== 'xlsx' && format !== 'csv' && format !== 'sql') return;

    setError('');
    setIsDownloading(true);
    try {
      const { blob, filename } = await download(format);
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = filename;
      document.body.append(link);
      try {
        link.click();
      } finally {
        link.remove();
        window.setTimeout(() => URL.revokeObjectURL(url), 1000);
      }
    } catch {
      setError('Не удалось скачать файл. Попробуйте ещё раз.');
    } finally {
      setIsDownloading(false);
    }
  }

  return (
    <form className={styles.form} aria-label="Экспорт результата" onSubmit={handleSubmit}>
      <div className={styles.controls}>
        <label className={styles.label}>
          Формат экспорта
          <select name="format" disabled={isDownloading} aria-describedby={statusId}>
            {Object.entries(exportFormats).map(([format, label]) => (
              <option key={format} value={format}>{label}</option>
            ))}
          </select>
        </label>
        <button type="submit" disabled={!download || isDownloading}>
          {isDownloading ? 'Подготовка файла…' : 'Скачать'}
        </button>
      </div>
      <div id={statusId} role="status" className={styles.status}>
        {download ? error : 'Скачивание станет доступно после подключения серверного экспорта.'}
      </div>
    </form>
  );
}
