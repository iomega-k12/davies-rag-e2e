/** A problem with a request. The message can be shown to the user. */
export class ApiError extends Error {
  /**
   * @param {string} message
   * @param {number} status The HTTP status, or 0 if the server can't be reached.
   * @param {Record<string, string[]>} fields For each wrong field, what is wrong.
   */
  constructor(message, status = 0, fields = {}) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.fields = fields;
  }

  static unreachable() {
    return new ApiError('Cannot reach the server. Check your connection and try again.');
  }

  get isUnreachable() {
    return this.status === 0;
  }
}
