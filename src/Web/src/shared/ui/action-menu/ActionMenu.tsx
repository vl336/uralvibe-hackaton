import { useId, useRef, type ReactNode } from 'react';
import { Button } from '../button/Button';
import { IconButton } from '../icon-button/IconButton';
import styles from './ActionMenu.module.css';

type ActionMenuProps = {
  label: string;
  compact?: boolean;
  triggerContent?: ReactNode;
  triggerClassName?: string;
  align?: 'start' | 'end';
  items: readonly {
    id: string;
    label: string;
    hint?: string;
    disabled?: boolean;
    selected?: boolean;
    checked?: boolean;
    onSelect: () => void;
  }[];
};

export function ActionMenu({ label, compact, items, triggerContent, triggerClassName, align = 'start' }: ActionMenuProps) {
  const id = useId();
  const panel = useRef<HTMLDivElement>(null);
  const trigger = useRef<HTMLButtonElement>(null);

  return (
    <>
      {triggerContent ? (
        <Button
          ref={trigger}
          variant="secondary"
          size="compact"
          className={[styles.trigger, triggerClassName].filter(Boolean).join(' ')}
          aria-label={label}
          popoverTarget={id}
          disabled={items.length === 0}
        >{triggerContent}</Button>
      ) : (
        <IconButton
          ref={trigger}
          icon="more"
          compact={compact}
          aria-label={label}
          popoverTarget={id}
          disabled={items.length === 0}
        />
      )}
      <div
        ref={panel}
        id={id}
        className={styles.panel}
        data-compact={compact || undefined}
        data-align={align}
        popover="auto"
        role="group"
        aria-label={label}
      >
        {items.map((item) => {
          const isSwitch = item.checked !== undefined;
          return (
            <button
              key={item.id}
              type="button"
              className={styles.item}
              disabled={item.disabled}
              role={isSwitch ? 'switch' : undefined}
              aria-checked={item.checked}
              aria-pressed={isSwitch ? undefined : item.selected}
              onClick={() => {
                if (!isSwitch) {
                  panel.current?.hidePopover();
                  trigger.current?.focus();
                }
                item.onSelect();
              }}
            >
              {item.label}
              {item.hint && <span className={styles.hint}>{item.hint}</span>}
              {isSwitch && <span className={styles.switchTrack} aria-hidden="true" />}
            </button>
          );
        })}
      </div>
    </>
  );
}
