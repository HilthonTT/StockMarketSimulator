"use client";

import { useEffect } from "react";

import { SessionLayout } from "@/modules/auth/ui/layouts/session-layout";
import { StockFeedProvider } from "@/modules/market/providers/stock-feed-provider";
import { useWatchlist } from "@/modules/market/hooks/use-watchlist";
import { TradeDialog } from "@/modules/transactions/ui/components/trade-dialog";
import { useOrderFillNotifications } from "@/modules/orders/hooks/use-orders";
import { useProgressNotifications } from "@/modules/progress/hooks/use-progress";
import { useNewsSeed } from "@/modules/market/hooks/use-news";

import { AppHeader } from "../components/app-header";
import { CommandSearch } from "../components/command-search";
import { StatusBar } from "../components/status-bar";

interface AppShellProps {
  children: React.ReactNode;
}

/** Signed-in layout: header navigation, live status bar and global dialogs. */
export const AppShell = ({ children }: AppShellProps) => {
  useEffect(() => {
    void useWatchlist.persist.rehydrate();
  }, []);

  return (
    <SessionLayout>
      <StockFeedProvider>
        <div className="flex min-h-svh flex-col">
          <AppHeader />
          <main className="mx-auto flex w-full max-w-[1400px] flex-1 flex-col gap-6 px-4 pt-8 pb-16 md:px-6">{children}</main>
          <StatusBar />
        </div>

        <BackgroundWork />
        <TradeDialog />
        <CommandSearch />
      </StockFeedProvider>
    </SessionLayout>
  );
};

/** App-wide background work: order and progress toasts, and the initial news load. */
const BackgroundWork = () => {
  useOrderFillNotifications();
  useNewsSeed();
  useProgressNotifications();
  return null;
};
