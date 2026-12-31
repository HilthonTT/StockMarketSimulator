import NextAuth from "next-auth";
import { jwtDecode } from "jwt-decode";

import authConfig from "./auth.config";
import { JWT_INVALID_ERROR } from "./constants";
import { refreshTokens } from "./server/refresh";

/** Access tokens live 15 minutes; renew them a little early so requests never carry an expired one. */
const REFRESH_WINDOW_SECONDS = 120;

function getExpiry(accessToken: string | undefined) {
  if (!accessToken) {
    return undefined;
  }

  try {
    return jwtDecode<{ exp?: number }>(accessToken).exp;
  } catch {
    return undefined;
  }
}

export const { handlers, signIn, signOut, auth } = NextAuth({
  pages: {
    signIn: "/login",
    error: "/login",
  },
  callbacks: {
    async jwt({ token, user }) {
      const now = Math.floor(Date.now() / 1000);

      if (user) {
        const extendedUser = user as typeof user & {
          accessToken: string;
          refreshToken?: string;
          expiresAt?: number;
          id: string;
        };

        token.accessToken = extendedUser.accessToken;
        token.refreshToken = extendedUser.refreshToken;
        token.expiresAt = extendedUser.expiresAt;
        token.userId = extendedUser.id;
      }

      const exp = getExpiry(token.accessToken);

      // Never reached the API (no token at all).
      if (!exp) {
        return null;
      }

      if (exp - now > REFRESH_WINDOW_SECONDS) {
        return token;
      }

      const refreshed = token.refreshToken ? await refreshTokens(token.refreshToken) : null;

      if (refreshed) {
        token.accessToken = refreshed.accessToken;
        token.refreshToken = refreshed.refreshToken;
        return token;
      }

      return exp > now ? token : null;
    },

    session({ session, token }) {
      const now = Math.floor(Date.now() / 1000);

      const exp = getExpiry(token.accessToken);

      session.accessToken = token.accessToken;
      // The refresh token stays in the encrypted, http-only cookie. Sessions are readable by page scripts.
      session.expiresAt = token.expiresAt;
      session.user = {
        ...session.user,
        id: token.userId,
      };

      if (!exp || exp < now) {
        session.error = JWT_INVALID_ERROR;
      }

      return session;
    },
  },
  session: { strategy: "jwt" },
  ...authConfig,
});
