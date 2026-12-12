import type { ComponentProps } from 'react';
import styles from './TextLink.module.css';

type TextLinkProps = ComponentProps<'a'> & { href: string };

export function TextLink({ className, ...props }: TextLinkProps) {
  return <a {...props} className={[styles.link, className].filter(Boolean).join(' ')} />;
}
