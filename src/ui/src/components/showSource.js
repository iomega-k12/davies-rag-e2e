export const sourceId = (messageId, number) => `${messageId}source-${number}`;

/** Opens a source below its answer and moves the keyboard there. */
export function showSource(messageId, number) {
  const source = document.getElementById(sourceId(messageId, number));
  if (!source) return;
  source.open = true;
  source.scrollIntoView({ block: 'nearest', behavior: 'smooth' });
  source.querySelector('summary').focus({ preventScroll: true });
}
