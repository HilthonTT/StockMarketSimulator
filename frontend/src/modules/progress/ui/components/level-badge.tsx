"use client";

import Link from "next/link";
import { FlameIcon } from "lucide-react";

import { cn, formatNumber } from "@/lib/utils";
import { useHydrated } from "@/hooks/use-hydrated";
import { Hint } from "@/components/hint";

import { useProgress } from "../../hooks/use-progress";
import { ProgressBar } from "./progress-bar";

/** Level, XP and streak in the header; links to the progress page. */
export const LevelBadge = () => {
  const { data } = useProgress();
  const hydrated = useHydrated();

  if (!data || !hydrated) {
    return null;
  }

  return (
    <Hint label={`${formatNumber(data.xpIntoLevel)} of ${formatNumber(data.xpForNextLevel)} XP to level ${data.level + 1}`}>
      <Link href="/progress" className="hidden w-24 flex-col gap-1.5 rounded-md px-2 py-1 text-xs hover:bg-muted sm:flex">
        <span className="flex items-center justify-between font-medium">
          Level {data.level}
          {/* The flame is lit once today's trade is in. */}
          <span className={cn("inline-flex items-center gap-0.5 tabular-nums", !data.tradedToday && "text-muted-foreground")}>
            <FlameIcon className={cn("size-3", data.tradedToday && "fill-current")} aria-hidden="true" />
            {data.streakDays}
            <span className="sr-only">day streak{data.tradedToday ? "" : ", trade today to keep it"}</span>
          </span>
        </span>
        <ProgressBar value={data.xpIntoLevel} max={data.xpForNextLevel} label="XP to the next level" className="h-0.5" />
      </Link>
    </Hint>
  );
};
