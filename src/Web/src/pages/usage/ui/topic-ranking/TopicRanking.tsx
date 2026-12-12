import type { UsageDashboard } from '../../api/dashboard';
import { formatCount, formatRatio } from '../../lib/format';
import styles from './TopicRanking.module.css';

type Props = Pick<UsageDashboard, 'topics' | 'questions'>;

export function TopicRanking({ topics, questions }: Props) {
  return (
    <section aria-labelledby="usage-topics">
      <h2 id="usage-topics">Популярные темы</h2>
      <p>Количество и доля от всех вопросов, включая повторы</p>
      {topics.length === 0 ? (
        <p className={styles.empty}>Темы пока не определены.</p>
      ) : (
        <ol className={styles.topics}>
          {topics.map(({ topic, questions: count }) => (
            <li key={topic}>
              <span>{topic}</span>
              <strong>{formatCount(count)}</strong>
              <span className={styles.share}>{formatRatio(count / questions)}</span>
              <span className={styles.track} aria-hidden="true">
                <span style={{ inlineSize: `${100 * count / questions}%` }} />
              </span>
            </li>
          ))}
        </ol>
      )}
    </section>
  );
}
