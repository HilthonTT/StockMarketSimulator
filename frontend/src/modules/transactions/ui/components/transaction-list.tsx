import Link from "next/link";

import { cn, formatCurrency, formatNumber } from "@/lib/utils";
import { assetHref, displaySymbol } from "@/lib/assets";
import { LocalTime } from "@/components/local-time";
import { AssetIcon } from "@/components/asset-icon";

import type { TransactionResponse } from "../../types";
import { isBuy, SideBadge } from "./side-badge";

interface TransactionListProps {
  transactions: TransactionResponse[];
  className?: string;
}

/** Compact activity feed: "BUY 3 AAPL @ $190.12 · 2 minutes ago". */
export const TransactionList = ({ transactions, className }: TransactionListProps) => {
  return (
    <ul className={cn("divide-y", className)}>
      {transactions.map((transaction) => {
        const total = transaction.amount * transaction.quantity;

        return (
          <li key={transaction.id} className="flex items-center gap-3 py-3">
            <AssetIcon ticker={transaction.ticker} size="sm" />
            <div className="min-w-0 flex-1">
              <p className="flex items-center gap-1.5 truncate text-sm">
                <SideBadge type={transaction.type} />
                {formatNumber(transaction.quantity)}{" "}
                <Link
                  href={assetHref(transaction.ticker)}
                  className="font-semibold hover:underline"
                >
                  {displaySymbol(transaction.ticker.toUpperCase())}
                </Link>{" "}
                <span className="num text-muted-foreground">@ {formatCurrency(transaction.amount)}</span>
              </p>
              <p className="text-xs text-muted-foreground">
                <LocalTime value={transaction.createdOnUtc} pattern="relative" />
              </p>
            </div>
            <span
              className="num text-sm"
            >
              {isBuy(transaction.type) ? "-" : "+"}
              {formatCurrency(total)}
            </span>
          </li>
        );
      })}
    </ul>
  );
};
