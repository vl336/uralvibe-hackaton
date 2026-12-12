import { useState } from 'react';
import { QueryComposer } from '@/pages/home/ui/query-composer/QueryComposer';
import grain from '@/shared/styles/page-grain.module.css';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import { Button } from '@/shared/ui/button/Button';
import { Checkbox } from '@/shared/ui/checkbox/Checkbox';
import { Icon } from '@/shared/ui/icon/Icon';
import { IconButton } from '@/shared/ui/icon-button/IconButton';
import { SegmentedControl } from '@/shared/ui/segmented-control/SegmentedControl';
import { Select } from '@/shared/ui/select/Select';
import { TextField } from '@/shared/ui/text-field/TextField';
import { TextLink } from '@/shared/ui/text-link/TextLink';
import styles from './ThemePreview.module.css';

const views = [
  { value: 'table', label: 'Таблица' },
  { value: 'chart', label: 'График' },
  { value: 'text', label: 'Текст' },
] as const;

type Theme = 'paper' | 'white';
type View = (typeof views)[number]['value'];

export function ThemePreview({ theme }: { theme: Theme }) {
  const [view, setView] = useState<View>('table');
  const [action, setAction] = useState('');

  return (
    <section className={`${styles.theme} ${grain.grain}`} data-theme={theme} aria-labelledby={theme}>
      <h2 id={theme}>{theme === 'paper' ? 'Paper' : 'White'}</h2>
      <QueryComposer onSubmit={setAction} />
      <div className={styles.form}>
        <TextField
          label="Имя и фамилия"
          placeholder="Например, Анна Иванова"
          leadingIcon={<Icon name="user" />}
        />
        <TextField label="Пароль" placeholder="Введите пароль" type="password" passwordToggle />
        <Checkbox>Согласен с условиями обработки персональных данных</Checkbox>
        <Button fullWidth>Создать аккаунт</Button>
        <TextLink href="#ui-kit">Войти</TextLink>
      </div>
      <div className={styles.filters}>
        <Select label="Подразделение" defaultValue="all">
          <option value="all">Все подразделения</option>
          <option value="product">Продукт</option>
        </Select>
        <SegmentedControl<View>
          label="Вид результата"
          options={views}
          value={view}
          onChange={setView}
        />
        <Button className={styles.secondary} variant="secondary">Фильтры</Button>
      </div>
      <div className={styles.actions}>
        <IconButton icon="send" aria-label="Отправить" />
        <IconButton icon="send" compact aria-label="Отправить в чат" />
        <ActionMenu
          label="Действия"
          items={[
            { id: 'new', label: 'Новый запрос', onSelect: () => setAction('Новый запрос') },
            { id: 'export', label: 'Экспорт CSV', onSelect: () => setAction('Экспорт CSV') },
          ]}
        />
        <IconButton icon="close" aria-label="Закрыть" />
        <output>{action}</output>
      </div>
    </section>
  );
}
