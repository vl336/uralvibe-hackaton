import type { UsageDashboard } from '../../api/dashboard';
import { formatCost, formatCount, formatDuration } from '../../lib/format';
import styles from './UsageDetails.module.css';

export function UsageDetails({ data }: { data: UsageDashboard }) {
  const { all, typical } = data.latency;
  const timings = [['Типовые', typical], ['Все', all]] as const;
  const calls = [
    ['Вызовы модели для ответа', data.llmCalls],
    ['Вызовы модели для оценки', data.judgeCalls],
    ['Входные токены', data.inputTokens],
    ['Выходные токены', data.outputTokens],
    ['Вопросы с расчётом стоимости', data.pricedQuestions],
  ] as const;
  const processing = [
    ['В работе', data.running],
    ['Отменено', data.cancelled],
    ['Ошибки при ответе', data.failed],
    ['Ожидают оценки', data.quality.pending],
    ['Ошибки оценки', data.quality.failed],
  ] as const;

  return (
    <details className={styles.details}>
      <summary>
        <span>Время ответа и расходы</span>
        <span>Вызовов модели для ответа · {formatCount(data.llmCalls)}</span>
      </summary>
      <div className={styles.grid}>
        <section>
          <h3>Время ответа</h3>
          <table>
            <thead>
              <tr><th>Вопросы</th><th>Замеры</th><th>p50</th><th>p95</th></tr>
            </thead>
            <tbody>
              {timings.map(([label, stats]) => (
                <tr key={label}>
                  <th scope="row">{label}</th>
                  <td>{formatCount(stats.count)}</td>
                  <td>{formatDuration(stats.p50Ms)}</td>
                  <td>{formatDuration(stats.p95Ms)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <p>Половина ответов укладывается в p50, около 95% — в p95. Цель для типовых вопросов — до 10 секунд.</p>
        </section>
        <section>
          <h3>Расходы на модель</h3>
          <dl>
            {calls.map(([label, count]) => (
              <div key={label}><dt>{label}</dt><dd>{formatCount(count)}</dd></div>
            ))}
            <div><dt>Стоимость ответов</dt><dd>{formatCost(data.cost, data.costUnit)}</dd></div>
          </dl>
        </section>
        <section>
          <h3>Обработка и оценка</h3>
          <dl>
            {processing.map(([label, count]) => (
              <div key={label}><dt>{label}</dt><dd>{formatCount(count)}</dd></div>
            ))}
          </dl>
        </section>
      </div>
    </details>
  );
}
