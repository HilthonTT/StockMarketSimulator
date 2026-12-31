import Link from "next/link";

import { formatCurrency } from "@/lib/utils";
import { STARTING_CASH } from "@/constants";
import { Logo } from "@/components/logo";
import { ModeToggle } from "@/components/mode-toggle";

interface AuthLayoutProps {
  children: React.ReactNode;
}

const FACTS = [
  { value: formatCurrency(STARTING_CASH), text: "in virtual cash to start with" },
  { value: "Every second", text: "prices tick, and news moves them" },
  { value: "Around the clock", text: "crypto trades when stocks are closed" },
  { value: "Every day", text: "new challenges and a live leaderboard" },
];

export const AuthLayout = ({ children }: AuthLayoutProps) => {
  return (
    <div className="grid min-h-svh lg:grid-cols-2">
      <div className="flex flex-col gap-6 p-6 md:p-10">
        <header className="flex items-center justify-between">
          <Link href="/" aria-label="StockMarketSimulator home">
            <Logo />
          </Link>
          <ModeToggle />
        </header>

        <main className="flex flex-1 items-center justify-center">
          <div className="w-full max-w-sm">{children}</div>
        </main>

        <p className="text-center text-xs text-muted-foreground">
          A paper-trading simulator. No real money, no real orders.
        </p>
      </div>

      <aside className="hidden flex-col justify-between gap-12 overflow-hidden bg-foreground p-12 text-background lg:flex">
        <h2 className="max-w-md text-5xl font-semibold leading-[1.05] tracking-tighter text-balance">
          Practice the market. Keep your money.
        </h2>

        {/* Decorative price line. */}
        <svg viewBox="0 0 600 220" className="-mx-12 w-[calc(100%+6rem)]" fill="none" aria-hidden="true">
          <path
            d="M0 196H48V176H92V190H138V150H190V164H232V122H286V138H330V92H384V108H424V64H478V80H520V34H600"
            stroke="currentColor"
            strokeWidth="3"
          />
        </svg>

        <dl className="grid grid-cols-2 gap-x-8 gap-y-6">
          {FACTS.map((fact) => (
            <div key={fact.value} className="border-t border-background/25 pt-3">
              <dt className="font-semibold">{fact.value}</dt>
              <dd className="mt-0.5 text-sm text-background/70">{fact.text}</dd>
            </div>
          ))}
        </dl>
      </aside>
    </div>
  );
};
