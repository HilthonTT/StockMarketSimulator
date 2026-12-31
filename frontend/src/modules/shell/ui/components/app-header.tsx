"use client";

import Link from "next/link";
import { useState } from "react";
import { usePathname } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { MenuIcon } from "lucide-react";

import { LevelBadge } from "@/modules/progress/ui/components/level-badge";

import { useTRPC } from "@/trpc/client";
import { cn, formatCurrency } from "@/lib/utils";
import { Hint } from "@/components/hint";
import { Logo } from "@/components/logo";
import { Button } from "@/components/ui/button";
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle, SheetTrigger } from "@/components/ui/sheet";
import { Skeleton } from "@/components/ui/skeleton";

import { accountNav, isNavActive, tradingNav } from "../../nav";
import { CommandSearchTrigger } from "./command-search";
import { UserMenu } from "./user-menu";

export const AppHeader = () => (
  <header className="sticky top-0 z-30 border-b bg-background">
    <div className="mx-auto flex h-14 w-full max-w-[1400px] items-center gap-2 px-4 md:px-6">
      <MobileNav />
      <Link href="/" aria-label="StockMarketSimulator home" className="mr-2 rounded-sm xl:mr-4">
        <Logo wordClassName="hidden min-[1400px]:inline" />
      </Link>

      <DesktopNav />

      <div className="ml-auto flex items-center gap-1.5 sm:gap-3">
        <CommandSearchTrigger />
        <LevelBadge />
        <Cash />
        <UserMenu />
      </div>
    </div>
  </header>
);

const DesktopNav = () => {
  const pathname = usePathname();

  return (
    <nav aria-label="Main" className="hidden h-full items-stretch lg:flex">
      {tradingNav.map((item) => {
        const isActive = isNavActive(pathname, item.href);

        return (
          <Link
            key={item.href}
            href={item.href}
            aria-current={isActive ? "page" : undefined}
            className={cn(
              "-mb-px flex items-center border-b-2 border-transparent px-2.5 text-sm text-muted-foreground transition-colors hover:text-foreground",
              isActive && "border-foreground font-medium text-foreground"
            )}
          >
            {item.title}
          </Link>
        );
      })}
    </nav>
  );
};

const MobileNav = () => {
  const pathname = usePathname();
  const [open, setOpen] = useState(false);

  return (
    <Sheet open={open} onOpenChange={setOpen}>
      <SheetTrigger asChild>
        <Button variant="ghost" size="icon" className="-ml-2 lg:hidden" aria-label="Open navigation">
          <MenuIcon className="size-5" />
        </Button>
      </SheetTrigger>
      <SheetContent side="left" className="w-72 gap-0">
        <SheetHeader className="border-b">
          <SheetTitle>
            <Logo />
          </SheetTitle>
          <SheetDescription className="sr-only">Pages</SheetDescription>
        </SheetHeader>
        <nav aria-label="Main" className="flex flex-col p-2">
          {[...tradingNav, ...accountNav].map((item) => {
            const isActive = isNavActive(pathname, item.href);

            return (
              <Link
                key={item.href}
                href={item.href}
                aria-current={isActive ? "page" : undefined}
                onClick={() => setOpen(false)}
                className={cn(
                  "flex items-center gap-3 rounded-md px-3 py-2.5 text-sm text-muted-foreground hover:bg-muted hover:text-foreground",
                  isActive && "bg-secondary font-medium text-foreground"
                )}
              >
                <item.icon className="size-4" aria-hidden="true" />
                {item.title}
              </Link>
            );
          })}
        </nav>
      </SheetContent>
    </Sheet>
  );
};

const Cash = () => {
  const trpc = useTRPC();
  const { data: budget } = useQuery(trpc.budgets.getOne.queryOptions());

  return (
    <Hint label="Cash available to invest">
      <Link href="/portfolio" className="rounded-md px-1 py-1 text-sm font-semibold tabular-nums hover:underline">
        <span className="sr-only">Cash: </span>
        {budget ? formatCurrency(budget.amount) : <Skeleton className="h-4 w-16" />}
      </Link>
    </Hint>
  );
};
