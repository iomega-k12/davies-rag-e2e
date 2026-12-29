import { ApiError } from './ApiError.js';

/** Sends a request, and turns every failure into an ApiError. */
export async function request(path, { method = 'GET', body, signal } = {}) {
  let response;
  try {
    response = await fetch(`/api${path}`, {
      method,
      signal,
      headers: body ? { 'Content-Type': 'application/json' } : {},
      body: body && JSON.stringify(body),
    });
  } catch (error) {
    if (signal?.aborted) throw error;
    throw ApiError.unreachable();
  }
  if (!response.ok) throw await toError(response);
  return response;
}

export async function requestJson(path, options) {
  return (await request(path, options)).json();
}

/** The API describes problems as JSON. Anything else comes from nginx, which means that the API is down. */
async function toError(response) {
  const problem = await response.json().catch(() => null);
  return problem?.title ? new ApiError(problem.title, response.status, problem.errors) : ApiError.unreachable();
}
