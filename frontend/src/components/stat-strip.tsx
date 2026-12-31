import { cn } from "@/lib/utils";

export type Stat = { label: string; value: React.ReactNode; note?: React.ReactNode };

/** A row of figures in one panel, separated by hairlines. */
export const StatStrip = ({ items, className }: { items: Stat[]; className?: string }) => (
  <dl
    className={cn(
      "grid grid-cols-2 gap-px overflow-hidden rounded-lg border bg-border lg:grid-cols-4",
      className
    )}
  >
    {items.map((item) => (
      <div key={item.label} className="flex min-w-0 flex-col gap-1 bg-card px-5 py-4">
        <dt className="text-xs text-muted-foreground">{item.label}</dt>
        <dd className="truncate text-xl font-semibold tracking-tight tabular-nums">{item.value}</dd>
        {item.note && <dd className="text-xs text-muted-foreground">{item.note}</dd>}
      </div>
    ))}
  </dl>
);
