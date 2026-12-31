import { TRPCError } from "@trpc/server";

import type { UserResponse } from "@/modules/auth/types";
import type { PurchasedStockTickersResponse } from "@/modules/stocks/types";

import { fetchFromApi } from "@/lib/api";
import { clientIpHeaders } from "@/lib/client-ip";
import { createTRPCRouter, protectedProcedure } from "@/trpc/init";

import {
  DisableTwoFactorSchema,
  EnableTwoFactorSchema,
  SetUpTwoFactorSchema,
  UpdatePasswordSchema,
  UpdateUsernameSchema,
} from "../schemas";
import type { TwoFactorSetup, TwoFactorStatus } from "../types";

export const usersRouter = createTRPCRouter({
  getCurrent: protectedProcedure.query(async ({ ctx }) => {
    const { accessToken } = ctx;

    const userResponse = await fetchFromApi<UserResponse>({
      path: `/api/v1/users/me`,
      accessToken,
    });

    if (!userResponse) {
      throw new TRPCError({ code: "NOT_FOUND" });
    }

    return userResponse;
  }),
  updateUsername: protectedProcedure
    .input(UpdateUsernameSchema)
    .mutation(async ({ input, ctx }) => {
      const { accessToken, user } = ctx;

      await fetchFromApi({
        method: "PATCH",
        accessToken,
        path: `/api/v1/users/${user.id}`,
        body: {
          username: input.newUsername,
        },
        throwOnNotFound: true,
      });

      return true;
    }),
  updatePassword: protectedProcedure
    .input(UpdatePasswordSchema)
    .mutation(async ({ input, ctx }) => {
      const { accessToken, user } = ctx;

      await fetchFromApi({
        method: "POST",
        accessToken,
        path: `/api/v1/authentication/${user.id}/change-password`,
        headers: await clientIpHeaders(),
        throwOnNotFound: true,
        body: {
          currentPassword: input.currentPassword,
          newPassword: input.newPassword,
        },
      });

      return true;
    }),
  getTwoFactor: protectedProcedure.query(async ({ ctx }) => {
    const status = await fetchFromApi<TwoFactorStatus>({
      accessToken: ctx.accessToken,
      path: `/api/v1/authentication/${ctx.user.id}/two-factor`,
    });

    if (!status) {
      throw new TRPCError({ code: "NOT_FOUND" });
    }

    return status;
  }),
  setUpTwoFactor: protectedProcedure.input(SetUpTwoFactorSchema).mutation(async ({ input, ctx }) => {
    const setup = await fetchFromApi<TwoFactorSetup>({
      method: "POST",
      accessToken: ctx.accessToken,
      path: `/api/v1/authentication/${ctx.user.id}/two-factor/setup`,
      headers: await clientIpHeaders(),
      body: input,
      throwOnNotFound: true,
    });

    if (!setup) {
      throw new TRPCError({ code: "UNAUTHORIZED" });
    }

    return setup;
  }),
  enableTwoFactor: protectedProcedure.input(EnableTwoFactorSchema).mutation(async ({ input, ctx }) => {
    const result = await fetchFromApi<{ recoveryCodes: string[] }>({
      method: "POST",
      accessToken: ctx.accessToken,
      path: `/api/v1/authentication/${ctx.user.id}/two-factor/enable`,
      headers: await clientIpHeaders(),
      body: input,
      throwOnNotFound: true,
    });

    if (!result) {
      throw new TRPCError({ code: "UNAUTHORIZED" });
    }

    return result.recoveryCodes;
  }),
  disableTwoFactor: protectedProcedure.input(DisableTwoFactorSchema).mutation(async ({ input, ctx }) => {
    await fetchFromApi({
      method: "POST",
      accessToken: ctx.accessToken,
      path: `/api/v1/authentication/${ctx.user.id}/two-factor/disable`,
      headers: await clientIpHeaders(),
      body: input,
      throwOnNotFound: true,
    });

    return true;
  }),
  getPurchasedStockTickers: protectedProcedure.query(async ({ ctx }) => {
    const { accessToken, user } = ctx;

    const purchasedStockTickersResponse =
      await fetchFromApi<PurchasedStockTickersResponse>({
        path: `/api/v1/users/${user.id}/purchased-stock-tickers`,
        accessToken,
      });

    if (!purchasedStockTickersResponse) {
      throw new TRPCError({ code: "NOT_FOUND" });
    }

    if (!purchasedStockTickersResponse.tickers) {
      purchasedStockTickersResponse.tickers = [];
    }

    return purchasedStockTickersResponse;
  }),
});
