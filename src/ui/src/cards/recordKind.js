/** Which table the rows come from. A model can write its own SQL, so the columns decide and not a name. */
export function recordKind(columns) {
  if (columns.includes('ClaimNumber') && columns.includes('Status')) return 'claims';
  if (columns.includes('PolicyNumber')) return 'policies';
  if (columns.includes('CustomerNumber') && columns.includes('FullName')) return 'customers';
  return 'records';
}

/** ["City"], ["Leeds"] becomes { City: "Leeds" }. */
export const toObject = (columns, row) => Object.fromEntries(columns.map((column, index) => [column, row[index]]));

/** "ClaimedAmount" becomes "Claimed amount". */
export const columnLabel = (column) => {
  const words = column.replace(/([a-z])([A-Z])/g, '$1 $2').replaceAll('_', ' ').toLowerCase();
  return words.charAt(0).toUpperCase() + words.slice(1);
};

/** Amounts are in pounds. "(none)" is how the API writes an empty field. */
export function formatCell(column, value) {
  if (value === undefined || value === '(none)') return '–';
  if (/(Amount|Premium|Limit)$/.test(column) && /^-?\d+(\.\d+)?$/.test(value))
    return new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP', minimumFractionDigits: Number.isInteger(Number(value)) ? 0 : 2 }).format(value);
  return value;
}
