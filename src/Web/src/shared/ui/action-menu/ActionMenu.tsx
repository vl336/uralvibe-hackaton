import { useId, useRef, type ReactNode } from 'react';
import { Button } from '../button/Button';
import { IconButton } from '../icon-button/IconButton';
import styles from './ActionMenu.module.css';

type Action = {
  id: string;
  label: string;
  hint?: string;
  disabled?: boolean;
  selected?: boolean;
  checked?: boolean;
  onSelect: () => void;
};

type Submenu = {
  id: string;
  label: string;
  items: readonly Action[];
};

type ActionMenuProps = {
  label: string;
  compact?: boolean;
  triggerContent?: ReactNode;
  triggerClassName?: string;
  align?: 'start' | 'end';
  items: readonly (Action | Submenu)[];
};

export function ActionMenu({ label, compact, items, triggerContent, triggerClassName, align = 'start' }: ActionMenuProps) {
  const id = useId();
  const panel = useRef<HTMLDivElement>(null);
  const trigger = useRef<HTMLButtonElement>(null);

  function renderAction(item: Action, showCheck = false) {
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
        {showCheck && item.selected && <span className={styles.indicator} aria-hidden="true">✓</span>}
      </button>
    );
  }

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
          if (!('items' in item)) return renderAction(item);
          const submenuId = `${id}-${item.id}`;
          const openerId = `${submenuId}-opener`;
          function closeSubmenu() {
            document.getElementById(submenuId)?.hidePopover();
            document.getElementById(openerId)?.focus();
          }
          return (
            <div className={styles.submenuGroup} key={item.id}>
              <button
                type="button"
                id={openerId}
                className={styles.item}
                popoverTarget={submenuId}
                onKeyDown={(event) => {
                  if (event.key !== 'ArrowRight') return;
                  event.preventDefault();
                  event.currentTarget.click();
                }}
              >
                {item.label}
                <span className={styles.indicator} aria-hidden="true">›</span>
              </button>
              <div
                id={submenuId}
                className={`${styles.panel} ${styles.submenu}`}
                popover="auto"
                role="group"
                aria-label={item.label}
                onToggle={(event) => {
                  if (event.newState !== 'open') return;
                  const panel = event.currentTarget;
                  const choice = panel.querySelector<HTMLButtonElement>('[aria-pressed="true"]')
                    ?? panel.querySelector<HTMLButtonElement>('[aria-pressed]');
                  choice?.focus();
                }}
                onKeyDown={(event) => {
                  if (event.key !== 'ArrowLeft') return;
                  event.preventDefault();
                  closeSubmenu();
                }}
              >
                <button type="button" className={`${styles.item} ${styles.back}`} onClick={closeSubmenu}>
                  <span aria-hidden="true">‹</span> Назад
                </button>
                {item.items.map((action) => renderAction(action, true))}
              </div>
            </div>
          );
        })}
      </div>
    </>
  );
}
