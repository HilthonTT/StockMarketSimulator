import { cn } from "@/lib/utils";

interface ProgressBarProps {
  value: number;
  max: number;
  label: string;
  className?: string;
}

export const ProgressBar = ({ value, max, label, className }: ProgressBarProps) => {
  const shown = Math.max(0, Math.min(value, max));

  return (
    <div
      role="progressbar"
      aria-label={label}
      aria-valuemin={0}
      aria-valuemax={max}
      aria-valuenow={shown}
      className={cn("h-1 w-full overflow-hidden rounded-full bg-secondary", className)}
    >
      <div
        className="h-full rounded-full bg-foreground transition-[width] duration-500 motion-reduce:transition-none"
        style={{ width: `${max > 0 ? (shown / max) * 100 : 0}%` }}
      />
    </div>
  );
};
