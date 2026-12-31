"use client";

import { format, formatDistanceToNow } from "date-fns";

import { useHydrated } from "@/hooks/use-hydrated";
import { parseUtc } from "@/lib/utils";

interface LocalTimeProps {
  /** An API `*OnUtc` timestamp. */
  value: string;
  /** A date-fns pattern, or "relative" for "5 minutes ago". */
  pattern: string;
  className?: string;
}

/** A timestamp in the viewer's timezone. Only the browser knows it, so the server renders a blank. */
export const LocalTime = ({ value, pattern, className }: LocalTimeProps) => {
  const hydrated = useHydrated();
  const date = parseUtc(value);

  return (
    <time dateTime={date.toISOString()} className={className}>
      {!hydrated ? "\u00a0" : pattern === "relative" ? formatDistanceToNow(date, { addSuffix: true }) : format(date, pattern)}
    </time>
  );
};
