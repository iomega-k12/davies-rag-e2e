/** Opens only websites, in a new tab. Anything else, such as "javascript:...", stays plain text. */
export default function SafeLink({ url, children }) {
  return isWebsite(url) ? <a href={url} target="_blank" rel="noopener noreferrer">{children}</a> : <span>{children}</span>;
}

function isWebsite(url) {
  try {
    return ['http:', 'https:'].includes(new URL(url).protocol);
  } catch {
    return false;
  }
}
