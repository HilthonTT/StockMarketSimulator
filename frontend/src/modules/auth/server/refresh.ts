import { fetchFromApi } from "@/lib/api";

import type { TokenResponse } from "../types";

/** How long a finished refresh is reused by requests that still carry the old cookie. */
const REUSE_MS = 30_000;

declare global {
  var __smsRefreshes: Map<string, Promise<TokenResponse | null>> | undefined;
}

// Shared through globalThis because the proxy and the pages are separate bundles in one process.
const refreshes = (globalThis.__smsRefreshes ??= new Map());

/**
 * Exchanges a refresh token for new tokens. The API rotates refresh tokens on use, so parallel requests
 * with the same cookie must share one exchange; a second one would be rejected and sign the user out.
 */
export function refreshTokens(refreshToken: string): Promise<TokenResponse | null> {
  const existing = refreshes.get(refreshToken);

  if (existing) {
    return existing;
  }

  const refresh = fetchFromApi<TokenResponse>({
    method: "POST",
    path: "/api/v1/authentication/refresh-tokens",
    body: { refreshToken },
  }).catch(() => null);

  refreshes.set(refreshToken, refresh);

  void refresh.then((result) => {
    // A failure (e.g. the API restarting) may be retried at once; a success is reused briefly.
    setTimeout(() => refreshes.delete(refreshToken), result ? REUSE_MS : 0);
  });

  return refresh;
}
