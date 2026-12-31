import { TRPCError } from "@trpc/server";

import { z } from "zod";
import { createTRPCRouter, protectedProcedure } from "@/trpc/init";
import { fetchFromApi } from "@/lib/api";

import type { ShortenUrlResponse } from "../types";

export const shortenRouter = createTRPCRouter({
  getShortenUrl: protectedProcedure
    .input(
      z.object({
        ticker: z.string().regex(/^[A-Za-z0-9][A-Za-z0-9.-]{0,9}$/, "Invalid ticker"),
      })
    )
    .query(async ({ input }) => {
      const { ticker } = input;

      const shortenUrlResponse = await fetchFromApi<ShortenUrlResponse>({
        path: `/api/v1/shorten/ticker/${encodeURIComponent(ticker)}`,
      });

      if (!shortenUrlResponse) {
        throw new TRPCError({ code: "NOT_FOUND" });
      }

      return shortenUrlResponse;
    }),
});
