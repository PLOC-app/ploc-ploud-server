import { createPloudClient } from "../src/ploud.js";

export function createClient(answers = [], options = {}) {
  const requests = [];
  const queue = [...answers];
  const fetch = async (url, init) => {
    requests.push({ url: new URL(url), ...init });
    const answer = queue.length > 1 ? queue.shift() : queue[0] ?? json({});
    const response = typeof answer === "function" ? await answer(url, init) : answer;

    if (response instanceof Error) {
      throw response;
    }

    return response.clone();
  };

  return {
    requests,
    ploud: createPloudClient({ baseUrl: "https://ploud.example.com", token: "fake-token", fetch, ...options })
  };
}

export function json(body, status = 200) {
  return new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json" } });
}

export function failure(status, error, details = {}) {
  return json({ status: "error", ...(error ? { error } : {}), ...details }, status);
}

export function hang(_, { signal }) {
  return new Promise((_, reject) => signal.addEventListener("abort", () => reject(signal.reason)));
}

export function changes(saved = [], deleted = []) {
  return json({ saved, deleted });
}
