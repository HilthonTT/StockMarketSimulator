import { NextResponse } from "next/server";

import { SERVER_URL } from "@/constants";
import { auth } from "@/modules/auth/auth";

const isDevelopment = process.env.NODE_ENV !== "production";

/**
 * Only scripts carrying this request's nonce run, so injected markup can't execute. Connections are limited
 * to this app and the trading API.
 */
function contentSecurityPolicy(nonce: string) {
  const api = new URL(SERVER_URL).origin;
  const apiSocket = api.replace(/^http/, "ws");

  return [
    "default-src 'self'",
    `script-src 'self' 'nonce-${nonce}' 'strict-dynamic'${isDevelopment ? " 'unsafe-eval'" : ""}`,
    "style-src 'self' 'unsafe-inline'",
    `img-src 'self' blob: data: ${api}`,
    "font-src 'self'",
    `connect-src 'self' ${api} ${apiSocket}${isDevelopment ? " ws://localhost:*" : ""}`,
    "object-src 'none'",
    "base-uri 'self'",
    "form-action 'self'",
    "frame-ancestors 'none'",
  ].join("; ");
}

// `auth` renews the access token when it's about to expire. It has to happen here: pages can't set cookies.
export default auth((request) => {
  const nonce = btoa(crypto.randomUUID());
  const csp = contentSecurityPolicy(nonce);

  const headers = new Headers(request.headers);
  headers.set("x-nonce", nonce);
  headers.set("Content-Security-Policy", csp);

  const response = NextResponse.next({ request: { headers } });
  response.headers.set("Content-Security-Policy", csp);

  return response;
});

export const config = {
  matcher: ["/((?!_next/static|_next/image|api/auth|.*\\.(?:svg|png|jpg|ico)$).*)"],
};
