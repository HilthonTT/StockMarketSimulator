"use client";

import Link from "next/link";
import { NewspaperIcon, TrendingDownIcon, TrendingUpIcon } from "lucide-react";

import type { MarketIndex } from "@/modules/stocks/types";

import { cn, formatCurrency, formatIndex } from "@/lib/utils";
import { assetHref, displaySymbol } from "@/lib/assets";
import { AssetIcon } from "@/components/asset-icon";
import { LocalTime } from "@/components/local-time";
import { Sparkline } from "@/components/sparkline";
import { Card, CardAction, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";

import type { Quote } from "../../store";
import { useSparkline } from "../../hooks/use-price-history";
import { useFeedStore } from "../../store";
import { LivePrice } from "./live-price";
import { PercentChange } from "./price-change";


/** Headline card for the simulated index. Its value is in points, not dollars. */
export const IndexCard = ({ index }: { index: MarketIndex }) => (
  <Card>
    <CardHeader>
      <CardTitle>{index.name}</CardTitle>
      <CardAction className="text-xs text-muted-foreground">All simulated stocks</CardAction>
    </CardHeader>
    <CardContent className="flex items-baseline justify-between gap-3">
      <span className="text-2xl font-semibold tracking-tight tabular-nums">{formatIndex(index.value)}</span>
      <PercentChange ratio={index.changePercent} className="text-sm" />
    </CardContent>
  </Card>
);

const MoverRow = ({ quote }: { quote: Quote }) => (
  <li>
    <Link
      href={assetHref(quote.ticker)}
      className="-mx-2 flex items-center gap-3 rounded-md px-2 py-2 hover:bg-muted/60"
    >
      <AssetIcon ticker={quote.ticker} assetClass={quote.assetClass} size="sm" />
      <div className="min-w-0 flex-1">
        <p className="text-sm font-semibold">{displaySymbol(quote.ticker)}</p>
        <p className="truncate text-xs text-muted-foreground">{quote.name ?? quote.ticker}</p>
      </div>
      <div className="text-right">
        <p className="num text-sm">{formatCurrency(quote.price)}</p>
        <PercentChange ratio={quote.changePercent} className="num text-xs" />
      </div>
    </Link>
  </li>
);

/** Top gainers or losers of the day. */
export const MoversCard = ({ title, quotes, direction }: { title: string; quotes: Quote[]; direction: "up" | "down" }) => {
  const Icon = direction === "up" ? TrendingUpIcon : TrendingDownIcon;

  return (
    <Card className="gap-2">
      <CardHeader>
        <CardTitle className="flex items-center gap-2">
          <Icon className="size-4 text-muted-foreground" aria-hidden="true" />
          {title}
        </CardTitle>
      </CardHeader>
      <CardContent>
        {quotes.length === 0 ? (
          <p className="py-6 text-center text-sm text-muted-foreground">
            Nothing {direction === "up" ? "up" : "down"} yet today.
          </p>
        ) : (
          <ul>
            {quotes.map((quote) => (
              <MoverRow key={quote.ticker} quote={quote} />
            ))}
          </ul>
        )}
      </CardContent>
    </Card>
  );
};

/** Live market news (seeded from the API, then pushed over SignalR). */
export const NewsFeed = ({ limit = 6, className }: { limit?: number; className?: string }) => {
  const news = useFeedStore((state) => state.news);
  const items = news.slice(0, limit);

  return (
    <Card className={cn("gap-2", className)}>
      <CardHeader>
        <CardTitle className="flex items-center gap-2">
          <NewspaperIcon className="size-4 text-muted-foreground" aria-hidden="true" />
          Market news
        </CardTitle>
        <CardDescription>Headlines move prices.</CardDescription>
      </CardHeader>
      <CardContent>
        {items.length === 0 ? (
          <p className="py-6 text-center text-sm text-muted-foreground">No headlines yet. Stay tuned.</p>
        ) : (
          <ul className="divide-y" aria-live="polite">
            {items.map((item) => (
              <li key={item.id} className="flex gap-3 py-2.5">
                <AssetIcon ticker={item.ticker} size="sm" />
                <div className="min-w-0 flex-1">
                  <p className="text-sm leading-snug">{item.headline}</p>
                  <p className="mt-0.5 flex items-center gap-2 text-xs text-muted-foreground">
                    <Link href={assetHref(item.ticker)} className="font-semibold hover:underline">
                      {displaySymbol(item.ticker)}
                    </Link>
                    <PercentChange ratio={item.impactPercent} />
                    <LocalTime value={item.publishedOnUtc} pattern="relative" />
                  </p>
                </div>
              </li>
            ))}
          </ul>
        )}
      </CardContent>
    </Card>
  );
};

/** Sparkline of today's prices for table rows. */
export const QuoteSparkline = ({ quote, className }: { quote: Quote; className?: string }) => {
  const values = useSparkline(quote.ticker);

  return <Sparkline values={values} baseline={quote.previousClose} className={className} />;
};

/** Live price cell that flashes on ticks. */
export const QuotePrice = ({ quote }: { quote: Quote }) => <LivePrice quote={quote} className="num" />;
