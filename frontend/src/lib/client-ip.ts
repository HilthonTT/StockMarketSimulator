import "server-only";

import { headers } from "next/headers";

/**
 * Passes the visitor's address on to the API, which limits sign-in and registration per address; otherwise
 * all visitors would share this server's. The API ignores it unless this server is listed under its
 * `ForwardedHeaders:KnownProxies` or `KnownNetworks` settings.
 */
export async function clientIpHeaders(): Promise<Record<string, string>> {
  // Only the last entry was added by our own proxy; earlier ones come from the client and can be forged.
  const clientIp = (await headers()).get("x-forwarded-for")?.split(",").at(-1)?.trim();

  return clientIp ? { "X-Forwarded-For": clientIp } : {};
}
