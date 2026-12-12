import type { ComponentProps } from 'react';
import { Link, useInRouterContext } from 'react-router';
import styles from './TextLink.module.css';

type TextLinkProps = ComponentProps<'a'> & { href: string };

export function TextLink({ className, href, ...props }: TextLinkProps) {
  const inRouter = useInRouterContext();
  const mergedClassName = [styles.link, className].filter(Boolean).join(' ');
  const isInternalRoute = href.startsWith('/') && !href.startsWith('//');

  if (inRouter && isInternalRoute) {
    return <Link {...props} to={href} className={mergedClassName} />;
  }

  return <a {...props} href={href} className={mergedClassName} />;
}
