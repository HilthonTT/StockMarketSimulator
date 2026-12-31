"use client";

import { useMarket } from "@/modules/market/hooks/use-market";
import { IndexCard, MoversCard, NewsFeed } from "@/modules/market/ui/components/market-widgets";
import { usePortfolio } from "@/modules/portfolio/hooks/use-portfolio";
import { AccountValueChart } from "@/modules/portfolio/ui/components/account-value-chart";

import { DailyChallenges } from "@/modules/progress/ui/components/daily-challenges";
import { Skeleton } from "@/components/ui/skeleton";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { QueryBoundary } from "@/components/query-boundary";

import { AccountSummarySection } from "../sections/account-summary-section";
import { MarketWatchSection } from "../sections/market-watch-section";
import { HoldingsPreviewSection, RecentActivitySection } from "../sections/side-sections";

export const DashboardView = () => {
  return (
    <>
      <h1 className="sr-only">Dashboard</h1>
      <QueryBoundary fallback={<Skeleton className="h-[440px] w-full rounded-lg" />} errorTitle="Couldn't load your account">
        <AccountHero />
      </QueryBoundary>
      <AccountSummarySection />
      <div className="grid gap-6 lg:grid-cols-3">
        <div className="flex min-w-0 flex-col gap-6 lg:col-span-2">
          <MarketWatchSection />
          <RecentActivitySection />
        </div>
        <div className="flex min-w-0 flex-col gap-6">
          <HoldingsPreviewSection />
          <DailyChallenges />
          <MarketPulse />
          <NewsFeed limit={5} />
        </div>
      </div>
    </>
  );
};

/** The account value chart, once the user owns something. */
const AccountHero = () => {
  const portfolio = usePortfolio();

  if (portfolio.holdings.length === 0) {
    return null;
  }

  return <AccountValueChart portfolio={portfolio} />;
};

/** The index with today's biggest movers. */
const MarketPulse = () => {
  const { market, isLoading } = useMarket();

  if (isLoading) {
    return <Skeleton className="h-80 w-full rounded-lg" />;
  }

  if (!market) {
    return null;
  }

  return (
    <>
      <IndexCard index={market.index} />
      <Tabs defaultValue="gainers" className="gap-2">
        <TabsList>
          <TabsTrigger value="gainers">Gainers</TabsTrigger>
          <TabsTrigger value="losers">Losers</TabsTrigger>
        </TabsList>
        <TabsContent value="gainers">
          <MoversCard title="Top gainers today" quotes={market.gainers} direction="up" />
        </TabsContent>
        <TabsContent value="losers">
          <MoversCard title="Top losers today" quotes={market.losers} direction="down" />
        </TabsContent>
      </Tabs>
    </>
  );
};
