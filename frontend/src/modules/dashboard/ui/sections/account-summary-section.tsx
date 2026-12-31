"use client";

import { usePortfolio } from "@/modules/portfolio/hooks/use-portfolio";
import { PriceChange } from "@/modules/market/ui/components/price-change";
import { formatCurrency, formatPercent } from "@/lib/utils";
import { STARTING_CASH } from "@/constants";
import { Skeleton } from "@/components/ui/skeleton";
import { QueryBoundary } from "@/components/query-boundary";
import { StatStrip } from "@/components/stat-strip";

/** Cash, invested, today and unrealized P&L. The account value itself headlines the chart above it. */
export const AccountSummarySection = () => (
  <QueryBoundary errorTitle="Couldn't load your account" fallback={<Skeleton className="h-24 w-full rounded-lg" />}>
    <AccountSummary />
  </QueryBoundary>
);

const AccountSummary = () => {
  const portfolio = usePortfolio();
  const positions = portfolio.holdings.length;

  return (
    <StatStrip
      items={[
        {
          label: "Buying power",
          value: formatCurrency(portfolio.cash),
          note: `${formatPercent(portfolio.cashRatio, { signed: false })} of your account`,
        },
        {
          label: "Invested",
          value: formatCurrency(portfolio.investedValue),
          note: positions === 0 ? "No open positions" : `${positions} position${positions === 1 ? "" : "s"}`,
        },
        {
          label: "Today",
          value: <PriceChange change={portfolio.dayPnl} showIcon={false} className="font-semibold" />,
          note: formatPercent(portfolio.dayPnlRatio),
        },
        {
          label: "Unrealized P&L",
          value: <PriceChange change={portfolio.unrealizedPnl} showIcon={false} className="font-semibold" />,
          note: positions === 0 ? `You started with ${formatCurrency(STARTING_CASH)}` : formatPercent(portfolio.unrealizedPnlRatio),
        },
      ]}
    />
  );
};
