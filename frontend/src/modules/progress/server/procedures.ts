import { TRPCError } from "@trpc/server";

import { fetchFromApi } from "@/lib/api";
import { createTRPCRouter, protectedProcedure } from "@/trpc/init";

import type { ProgressResponse } from "../types";

export const progressRouter = createTRPCRouter({
  get: protectedProcedure.query(async ({ ctx }) => {
    const progress = await fetchFromApi<ProgressResponse>({
      accessToken: ctx.accessToken,
      path: `/api/v1/users/${ctx.user.id}/progress`,
    });

    if (!progress) {
      throw new TRPCError({ code: "NOT_FOUND", message: "Progress not found" });
    }

    return progress;
  }),
});
