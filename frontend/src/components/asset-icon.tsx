import { cn } from "@/lib/utils";
import { displaySymbol, isCryptoTicker } from "@/lib/assets";

interface AssetIconProps {
  ticker: string;
  /** Overrides detection from the ticker (`ETH-USD` is crypto). */
  assetClass?: "stock" | "crypto";
  size?: "sm" | "md" | "lg";
  className?: string;
}

const SIZES = {
  sm: "size-7 text-[10px]",
  md: "size-9 text-xs",
  lg: "size-12 text-sm",
};

/** Monogram for an asset: a square for stocks, a ring for crypto. */
export const AssetIcon = ({ ticker, assetClass, size = "md", className }: AssetIconProps) => {
  const isCrypto = (assetClass ?? (isCryptoTicker(ticker) ? "crypto" : "stock")) === "crypto";
  const symbol = displaySymbol(ticker.toUpperCase());
  const label = symbol.slice(0, 4);

  return (
    <span
      aria-hidden="true"
      className={cn(
        "relative inline-flex shrink-0 select-none items-center justify-center font-semibold tracking-tight text-foreground",
        isCrypto ? "rounded-full border border-input" : "rounded-md bg-secondary",
        SIZES[size],
        label.length > 3 && "text-[0.6rem]",
        className
      )}
    >
      {label}
    </span>
  );
};
