"use server";

import { AuthError } from "next-auth";
import { TRPCError } from "@trpc/server";
import { unstable_rethrow } from "next/navigation";
import { z } from "zod";

import { fetchFromApi } from "@/lib/api";

import { LoginSchema } from "../schemas";
import { auth, signIn, signOut } from "../auth";
import { DEFAULT_LOGIN_REDIRECT } from "../routes";

/** Parsed like a browser would, so "/\\evil.com" (which browsers read as "//evil.com") is caught too. */
const toSafeRedirect = (callbackUrl?: string | null) => {
  if (!callbackUrl?.startsWith("/")) {
    return DEFAULT_LOGIN_REDIRECT;
  }

  const base = "http://same-site.invalid";
  const url = URL.canParse(callbackUrl, base) ? new URL(callbackUrl, base) : null;

  return url?.origin === base ? `${url.pathname}${url.search}` : DEFAULT_LOGIN_REDIRECT;
};

/** `needsCode`: the password was right, and the account also wants a two-factor code. */
export type LoginResult = { error?: string; needsCode?: boolean } | undefined;

export const login = async (
  values: z.infer<typeof LoginSchema>,
  callbackUrl?: string | null
): Promise<LoginResult> => {
  const validatedFields = await LoginSchema.safeParseAsync(values);

  if (!validatedFields.success) {
    return { error: "Please enter a valid email and password." };
  }

  const { email, password, twoFactorCode } = validatedFields.data;

  // Only allow same-site relative redirects.
  const redirectTo = toSafeRedirect(callbackUrl);

  try {
    // Throws NEXT_REDIRECT on success, which Next turns into a client navigation.
    await signIn("credentials", { email, password, ...(twoFactorCode && { twoFactorCode }), redirectTo });
  } catch (error) {
    if (error instanceof AuthError) {
      if (error.type === "CredentialsSignin") {
        return { error: "That email or password is incorrect. After 10 failed attempts, sign-in pauses for 15 minutes." };
      }

      // authorize() throws when the API can't be reached (fetchFromApi raises a TRPCError).
      if (error.type === "CallbackRouteError") {
        const cause = error.cause?.err;

        if (cause instanceof TRPCError && cause.code === "TOO_MANY_REQUESTS") {
          return { error: "Too many attempts. Wait a minute, then try again." };
        }

        // The API only answers "forbidden" once the password checks out.
        if (cause instanceof TRPCError && cause.code === "FORBIDDEN") {
          return { needsCode: true, error: twoFactorCode ? cause.message : undefined };
        }

        return {
          error: "The trading server is unreachable right now. Make sure the API is running, then try again.",
        };
      }

      return { error: "We couldn't sign you in. Please try again." };
    }

    // NEXT_REDIRECT (a successful sign-in) must propagate; anything else becomes a friendly message.
    unstable_rethrow(error);

    console.error("Login failed:", error);
    return { error: "We couldn't reach the trading server. Please try again in a moment." };
  }
};

/** Revokes the API refresh tokens for this user, then clears the session. */
export const logout = async () => {
  const session = await auth();

  if (session?.user?.id && session.accessToken) {
    await fetchFromApi({
      accessToken: session.accessToken,
      path: `/api/v1/authentication/${session.user.id}/refresh-tokens`,
      method: "DELETE",
    }).catch(() => {
      // Signing out locally must still work when the API is unreachable.
    });
  }

  await signOut({ redirectTo: "/login" });
};
