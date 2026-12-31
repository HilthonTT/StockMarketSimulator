import { fetchFromApi } from "@/lib/api";
import { clientIpHeaders } from "@/lib/client-ip";
import {
  baseProcedure,
  createTRPCRouter,
  protectedProcedure,
} from "@/trpc/init";

import { auth, signOut } from "../auth";
import { ForgotPasswordSchema, RegisterSchema, ResetPasswordSchema } from "../schemas";
import { TokenResponse } from "../types";

export const authRouter = createTRPCRouter({
  current: baseProcedure.query(async () => {
    const session = await auth();

    return session?.user;
  }),
  getJwt: protectedProcedure.query(async ({ ctx }) => {
    return ctx.accessToken;
  }),
  register: baseProcedure.input(RegisterSchema).mutation(async ({ input }) => {
    const tokenResponse = await fetchFromApi<TokenResponse>({
      path: "/api/v1/authentication/register",
      method: "POST",
      body: input,
      headers: await clientIpHeaders(),
    });

    return tokenResponse;
  }),
  forgotPassword: baseProcedure.input(ForgotPasswordSchema).mutation(async ({ input }) => {
    await fetchFromApi({
      path: "/api/v1/authentication/forgot-password",
      method: "POST",
      body: input,
      headers: await clientIpHeaders(),
    });

    return true;
  }),
  resetPassword: baseProcedure.input(ResetPasswordSchema).mutation(async ({ input }) => {
    await fetchFromApi({
      path: "/api/v1/authentication/reset-password",
      method: "POST",
      body: input,
      headers: await clientIpHeaders(),
      throwOnNotFound: true,
    });

    return true;
  }),
  logout: protectedProcedure.mutation(async ({ ctx }) => {
    const { accessToken, user } = ctx;

    await Promise.all([
      signOut(),
      fetchFromApi({
        accessToken,
        path: `/api/v1/authentication/${user.id}/refresh-tokens`,
        method: "DELETE",
      }),
    ]);
  }),
});
