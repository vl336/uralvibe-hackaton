import { useId, useRef } from 'react';
import { IconButton } from '../icon-button/IconButton';
import styles from './ActionMenu.module.css';

type ActionMenuProps = {
  label: string;
  compact?: boolean;
  items: readonly {
    id: string;
    label: string;
    hint?: string;
    disabled?: boolean;
    onSelect: () => void;
  }[];
};

export function ActionMenu({ label, compact, items }: ActionMenuProps) {
  const id = useId();
  const panel = useRef<HTMLDivElement>(null);
  const trigger = useRef<HTMLButtonElement>(null);

  return (
    <>
      <IconButton
        ref={trigger}
        icon="more"
        compact={compact}
        aria-label={label}
        popoverTarget={id}
        disabled={items.length === 0}
      />
      <div
        ref={panel}
        id={id}
        className={styles.panel}
        data-compact={compact || undefined}
        popover="auto"
        role="group"
        aria-label={label}
      >
        {items.map((item) => (
          <button
            key={item.id}
            type="button"
            className={styles.item}
            disabled={item.disabled}
            onClick={() => {
              panel.current?.hidePopover();
              trigger.current?.focus();
              item.onSelect();
            }}
          >
            {item.label}
            {item.hint && <span className={styles.hint}>{item.hint}</span>}
          </button>
        ))}
      </div>
    </>
  );
}
