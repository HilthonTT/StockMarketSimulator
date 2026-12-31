import { cn } from "@/lib/utils";

/** The StockMarketSimulator mark: a cut-corner S. */
export const LogoMark = ({ className }: { className?: string }) => (
  <svg viewBox="14 14 36 36" className={cn("size-5 shrink-0 fill-current", className)} aria-hidden="true">
    <path d="M50 14H24L14 24V36H36V40H14V50H40L50 40V28H28V24H50Z" />
  </svg>
);

/** Mark + word mark. */
export const Logo = ({ className, wordClassName }: { className?: string; wordClassName?: string }) => (
  <span className={cn("flex items-center gap-2.5", className)}>
    <LogoMark />
    <span className={cn("text-sm font-semibold tracking-tight", wordClassName)}>StockMarketSimulator</span>
  </span>
);
