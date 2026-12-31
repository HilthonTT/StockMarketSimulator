"use client";

import Link from "next/link";

import { FeedStatus } from "@/modules/market/ui/components/feed-status";
import { PercentChange } from "@/modules/market/ui/components/price-change";
import { useMarket } from "@/modules/market/hooks/use-market";

import { formatIndex } from "@/lib/utils";
import { useHydrated } from "@/hooks/use-hydrated";

import { TickerTape } from "./ticker-tape";

/** Always-visible market line at the bottom: feed status, the index and live prices. */
export const StatusBar = () => (
  <footer className="sticky bottom-0 z-20 mt-auto flex h-9 shrink-0 items-stretch border-t bg-background text-xs">
    <div className="flex items-center gap-4 border-r px-4 md:px-6">
      <FeedStatus />
      <IndexValue />
    </div>
    <TickerTape />
  </footer>
);

const IndexValue = () => {
  const { market } = useMarket();
  const hydrated = useHydrated();

  if (!market || !hydrated) {
    return null;
  }

  return (
    <Link
      href="/markets"
      title="Price-weighted index of the simulated stocks"
      className="hidden items-center gap-2 tabular-nums hover:underline sm:flex"
    >
      <span className="text-muted-foreground">{market.index.name}</span>
      <span className="font-medium">{formatIndex(market.index.value)}</span>
      <PercentChange ratio={market.index.changePercent} />
    </Link>
  );
};
