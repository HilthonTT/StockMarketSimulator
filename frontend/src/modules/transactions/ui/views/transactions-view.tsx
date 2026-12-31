"use client";

import Link from "next/link";
import { useSuspenseInfiniteQuery } from "@tanstack/react-query";
import { ReceiptTextIcon } from "lucide-react";

import { useTRPC } from "@/trpc/client";
import { formatCurrency, formatNumber } from "@/lib/utils";
import { assetHref, displaySymbol } from "@/lib/assets";
import { PriceChange } from "@/modules/market/ui/components/price-change";
import { LocalTime } from "@/components/local-time";
import { AssetIcon } from "@/components/asset-icon";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { PageHeader } from "@/components/page-header";
import { QueryBoundary } from "@/components/query-boundary";
import { EmptyState } from "@/components/empty-state";
import { InfiniteScroll } from "@/components/infinite-scroll";

import { useTransactionFilters } from "../../hooks/use-transaction-filters";
import { toTransactionQueryInput } from "../../search-params";
import { TransactionFilters } from "../components/transaction-filters";
import { isBuy, SideBadge } from "../components/side-badge";

export const TransactionsView = () => {
  return (
    <>
      <PageHeader title="History" description="Every trade you've made, newest first. Pending limit and stop orders are under Orders." />
      <TransactionFilters />
      <QueryBoundary
        fallback={<Skeleton className="h-[480px] w-full rounded-lg" />}
        errorTitle="Couldn't load your history"
      >
        <TransactionsTable />
      </QueryBoundary>
    </>
  );
};

const TransactionsTable = () => {
  const trpc = useTRPC();
  const [filters, setFilters] = useTransactionFilters();

  const { data, hasNextPage, fetchNextPage, isFetchingNextPage } = useSuspenseInfiniteQuery(
    trpc.transactions.getMany.infiniteQueryOptions(toTransactionQueryInput(filters), {
      getNextPageParam: (lastPage) => lastPage.cursor ?? undefined,
    })
  );

  const transactions = data.pages.flatMap((page) => page.data);
  const isFiltered = !!filters.search || !!filters.from || !!filters.to;

  if (transactions.length === 0) {
    return (
      <EmptyState
        icon={ReceiptTextIcon}
        title={isFiltered ? "No trades match these filters" : "No trades yet"}
        description={
          isFiltered ? "Try a different ticker or date range." : "Buy your first stock and it will show up here."
        }
        action={
          isFiltered ? (
            <Button variant="outline" onClick={() => setFilters({ search: "", from: null, to: null })}>
              Clear filters
            </Button>
          ) : (
            <Button asChild>
              <Link href="/markets">Browse markets</Link>
            </Button>
          )
        }
      />
    );
  }

  return (
    <Card className="gap-0 overflow-hidden py-0">
      <Table>
        <TableHeader>
          <TableRow className="hover:bg-transparent">
            <TableHead className="pl-4">Date</TableHead>
            <TableHead>Side</TableHead>
            <TableHead>Symbol</TableHead>
            <TableHead className="text-right">Shares</TableHead>
            <TableHead className="text-right">Price</TableHead>
            <TableHead className="text-right">Total</TableHead>
            <TableHead className="pr-4 text-right">Profit</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {transactions.map((transaction) => {
            const ticker = transaction.ticker.toUpperCase();
            const buy = isBuy(transaction.type);

            return (
              <TableRow key={transaction.id}>
                <TableCell className="pl-4">
                  <div className="flex flex-col">
                    <LocalTime value={transaction.createdOnUtc} pattern="MMM d, yyyy" />
                    <LocalTime value={transaction.createdOnUtc} pattern="HH:mm:ss" className="num text-xs text-muted-foreground" />
                  </div>
                </TableCell>
                <TableCell>
                  <SideBadge type={transaction.type} />
                </TableCell>
                <TableCell>
                  <Link href={assetHref(ticker)} className="flex items-center gap-2 font-semibold hover:underline">
                    <AssetIcon ticker={ticker} size="sm" />
                    {displaySymbol(ticker)}
                  </Link>
                </TableCell>
                <TableCell className="num text-right">{formatNumber(transaction.quantity)}</TableCell>
                <TableCell className="num text-right">{formatCurrency(transaction.amount)}</TableCell>
                <TableCell className="num text-right">
                  {buy ? "-" : "+"}
                  {formatCurrency(transaction.amount * transaction.quantity)}
                </TableCell>
                <TableCell className="pr-4 text-right">
                  {transaction.realizedProfit === null ? (
                    <span className="text-muted-foreground">–</span>
                  ) : (
                    <PriceChange change={transaction.realizedProfit} showIcon={false} className="num" />
                  )}
                </TableCell>
              </TableRow>
            );
          })}
        </TableBody>
      </Table>
      <InfiniteScroll
        hasNextPage={hasNextPage}
        fetchNextPage={fetchNextPage}
        isFetchingNextPage={isFetchingNextPage}
      />
    </Card>
  );
};
