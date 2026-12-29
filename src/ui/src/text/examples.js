/** A question that shows what this group of users can ask. The API decides what they may see, not this file. */
const byGroup = {
  'US business user': 'What is the deductible for hail in the home policy?',
  'EU business user': 'What does the travel policy pay for a delayed flight?',
  'Executive': 'Which claims are in review?',
};

export const examplesFor = (user) =>
  [byGroup[user.group], 'Remember I prefer Fahrenheit', 'Weather in Pune?', 'Weather in Chennai?'].filter(Boolean);
