/** Plain words for the names that the API uses. Users never see the name of a function. */
const steps = {
  'Guard': 'Checked your question',
  'Cache': 'Looked for an earlier answer',
  'Plan': 'Chose where to look',
  'Search': 'Searched documents',
  'Database': 'Searched customer records',
  'Online': 'Searched the internet',
  'Search all': 'Combined the results',
  'Rerank': 'Sorted by relevance',
  'Fit': 'Selected the best passages',
  'Enough?': 'Checked if that is enough',
  'Write': 'Wrote the answer',
  'Write again': 'Wrote the answer again',
  'Check': 'Checked the answer',
};

const tools = {
  get_weather: 'Checking weather',
  get_local_time: 'Checking local time',
  show_preferences: 'Reading your preferences',
  save_preference: 'Saving preference',
};

export const preferences = {
  displayName: 'Display name',
  homeCity: 'Home city',
  temperatureUnit: 'Temperature unit',
  responseStyle: 'Response style',
  languages: 'Language',
  food: 'Food',
  travel: 'Travel',
  stay: 'Stay',
};

export const cities = ['Pune', 'Mumbai', 'Bangalore', 'Hyderabad', 'New Delhi'];

/** A running step brings its own sentence. */
const places = {
  us_policy: 'US policies',
  eu_policy: 'EU policies',
  financial: 'company reports',
  customer_database: 'customer records',
  assistant_tools: 'assistant tools',
};

/** What came out of a step. The plan names its sources the way the code does, so these are replaced. */
export const stepDetail = (step) => step.detail.replace(/\b[a-z]+_[a-z]+\b|\bfinancial\b/g, (name) => places[name] ?? name);

export const stepLabel = (step) => (step.status === 'running' ? step.detail : steps[step.name] ?? step.name);

/** What happens now. Between two steps the API reports nothing, so there is a sentence for that too. */
export function currentLabel({ steps: all, tools: used }) {
  const tool = used.find((one) => one.status === 'running');
  if (tool) return toolLabel(tool);
  const step = all.findLast((one) => one.status === 'running');
  if (step) return step.detail;
  return all.some((one) => ['Search', 'Database', 'Online'].includes(one.name)) ? 'Reading the sources' : 'Choosing where to look';
}

export const toolLabel = (tool) => tools[tool.name] ?? 'Using a tool';
