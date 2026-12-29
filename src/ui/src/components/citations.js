const pattern = /\[(\d+(?:\s*,\s*\d+)*)\]/g;

export const citePrefix = '#cite-';

/**
 * An extension for the Markdown renderer. It turns "[2]" into a link to source 2, but only if that source exists.
 * It works on the parsed text, so a number inside code or a real link stays as it is.
 */
export function citations(numbers) {
  const visit = (node) => {
    if (!node.children || node.type === 'link') return;
    node.children = node.children.flatMap((child) => (child.type === 'text' ? split(child.value, numbers) : [child]));
    node.children.forEach(visit);
  };
  return () => visit;
}

function split(text, known) {
  const nodes = [];
  let end = 0;
  for (const match of text.matchAll(pattern)) {
    const numbers = match[1].split(',').map(Number);
    if (!numbers.every((number) => known.includes(number))) continue;
    nodes.push({ type: 'text', value: text.slice(end, match.index) });
    nodes.push(...numbers.map((number) => ({ type: 'link', url: `${citePrefix}${number}`, children: [{ type: 'text', value: String(number) }] })));
    end = match.index + match[0].length;
  }
  return [...nodes, { type: 'text', value: text.slice(end) }];
}
