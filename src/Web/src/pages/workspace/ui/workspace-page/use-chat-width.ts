import { useLayoutEffect, useState, type RefObject } from 'react';

const storageKey = 'metron.workspace.chat-width';
const minimumChatWidth = 270;
const maximumChatWidth = 760;
const minimumReportWidth = 320;

function readWidth() {
  try {
    const width = Number(sessionStorage.getItem(storageKey));
    return Number.isFinite(width) && width >= minimumChatWidth && width <= maximumChatWidth ? width : null;
  } catch {
    return null;
  }
}

export function useChatWidth(workspaceRef: RefObject<HTMLElement | null>, parametersVisible: boolean) {
  const [preferredWidth, setPreferredWidth] = useState(readWidth);
  const [limits, setLimits] = useState({ defaultWidth: 336, maxWidth: minimumChatWidth });

  useLayoutEffect(() => {
    const workspace = workspaceRef.current;
    if (!workspace) return;

    function measure(element: HTMLElement) {
      const styles = getComputedStyle(element);
      const availableWidth = element.clientWidth - parseFloat(styles.paddingLeft) - parseFloat(styles.paddingRight);
      const parametersWidth = parametersVisible ? parseFloat(styles.gridTemplateColumns) || 0 : 0;
      const gap = parseFloat(styles.columnGap);
      const reportSpace = availableWidth - parametersWidth - gap * (parametersVisible ? 2 : 1);
      const maxWidth = Math.max(minimumChatWidth, Math.min(maximumChatWidth, Math.floor(reportSpace - minimumReportWidth)));
      const defaultWidth = Math.max(minimumChatWidth, Math.min(336, Math.round(window.innerWidth * 0.24)));
      setLimits((current) => current.defaultWidth === defaultWidth && current.maxWidth === maxWidth
        ? current
        : { defaultWidth, maxWidth });
    }

    const updateLimits = () => measure(workspace);
    updateLimits();
    const observer = new ResizeObserver(updateLimits);
    observer.observe(workspace);
    window.addEventListener('resize', updateLimits);
    return () => {
      observer.disconnect();
      window.removeEventListener('resize', updateLimits);
    };
  }, [workspaceRef, parametersVisible]);

  function rememberWidth(width: number) {
    try {
      sessionStorage.setItem(storageKey, String(width));
    } catch {
      // The panel can still be resized when browser storage is unavailable.
    }
  }

  return {
    width: Math.min(preferredWidth ?? limits.defaultWidth, limits.maxWidth),
    minWidth: minimumChatWidth,
    maxWidth: limits.maxWidth,
    setWidth: setPreferredWidth,
    rememberWidth,
  };
}
