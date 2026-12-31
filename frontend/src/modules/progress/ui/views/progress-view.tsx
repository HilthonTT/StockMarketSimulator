"use client";

import { CheckIcon, LockIcon } from "lucide-react";

import { cn, formatCurrency, formatNumber, formatPercent, formatSignedCurrency } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Card, CardAction, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { LocalTime } from "@/components/local-time";
import { PageHeader } from "@/components/page-header";
import { StatStrip } from "@/components/stat-strip";

import { useProgress } from "../../hooks/use-progress";
import type { Achievement, ProgressResponse } from "../../types";
import { DailyChallenges } from "../components/daily-challenges";
import { ProgressBar } from "../components/progress-bar";

export const ProgressView = () => {
  const { data, isError, refetch } = useProgress();

  return (
    <>
      <PageHeader title="Progress" description="XP comes from challenges and achievements. It never buys cash, so the leaderboard stays fair." />
      {data ? (
        <Progress progress={data} />
      ) : isError ? (
        <Card className="items-center">
          <p className="text-sm text-muted-foreground">Couldn&apos;t load your progress.</p>
          <Button variant="outline" size="sm" onClick={() => void refetch()}>
            Try again
          </Button>
        </Card>
      ) : (
        <Skeleton className="h-96 w-full rounded-lg" />
      )}
    </>
  );
};

const Progress = ({ progress }: { progress: ProgressResponse }) => {
  const { stats } = progress;
  const unlocked = progress.achievements.filter((achievement) => achievement.unlockedOnUtc).length;

  return (
    <>
      <div className="grid gap-4 lg:grid-cols-3">
        <Card className="justify-between">
          <CardHeader>
            <CardTitle className="text-muted-foreground">Level</CardTitle>
            <p className="text-5xl font-semibold tracking-tight tabular-nums text-foreground">{progress.level}</p>
          </CardHeader>
          <CardContent className="flex flex-col gap-2">
            <ProgressBar
              value={progress.xpIntoLevel}
              max={progress.xpForNextLevel}
              label="XP to the next level"
              className="h-1.5"
            />
            <p className="flex justify-between text-xs tabular-nums text-muted-foreground">
              <span>{formatNumber(progress.xp)} XP in total</span>
              <span>
                {formatNumber(progress.xpForNextLevel - progress.xpIntoLevel)} to level {progress.level + 1}
              </span>
            </p>
          </CardContent>
        </Card>
        <DailyChallenges className="lg:col-span-2" />
      </div>

      <StatStrip
        items={[
          {
            label: "Streak",
            value: `${progress.streakDays} ${progress.streakDays === 1 ? "day" : "days"}`,
            note: progress.tradedToday ? "Today counts" : "Trade today to extend it",
          },
          {
            label: "Win rate",
            value: stats.winRate === null ? "–" : formatPercent(stats.winRate, { signed: false }),
            note: `${formatNumber(stats.profitableSales)} of ${formatNumber(stats.sales)} sales`,
          },
          {
            label: "Realized profit",
            value: (
              <span className={cn(stats.realizedProfit > 0 && "text-gain", stats.realizedProfit < 0 && "text-loss")}>
                {formatSignedCurrency(stats.realizedProfit)}
              </span>
            ),
            note: `${formatNumber(stats.trades)} trades`,
          },
          {
            label: "Best sale",
            value: stats.bestSale > 0 ? formatCurrency(stats.bestSale) : "–",
            note: "Profit on one sale",
          },
        ]}
      />

      <Card>
        <CardHeader>
          <CardTitle>Achievements</CardTitle>
          <CardAction className="text-xs tabular-nums text-muted-foreground">
            {unlocked} of {progress.achievements.length}
          </CardAction>
        </CardHeader>
        <CardContent>
          <ul className="grid gap-x-8 sm:grid-cols-2">
            {progress.achievements.map((achievement) => (
              <AchievementRow key={achievement.code} achievement={achievement} />
            ))}
          </ul>
        </CardContent>
      </Card>
    </>
  );
};

const AchievementRow = ({ achievement }: { achievement: Achievement }) => {
  const isUnlocked = achievement.unlockedOnUtc !== null;
  const Icon = isUnlocked ? CheckIcon : LockIcon;

  return (
    <li className="flex items-center gap-3 border-b py-3">
      <span
        className={cn(
          "flex size-8 shrink-0 items-center justify-center rounded-md",
          isUnlocked ? "bg-primary text-primary-foreground" : "bg-secondary text-muted-foreground"
        )}
      >
        <Icon className="size-4" aria-hidden="true" />
        <span className="sr-only">{isUnlocked ? "Unlocked" : "Locked"}</span>
      </span>
      <div className="min-w-0 flex-1">
        <p className={cn("text-sm font-medium", !isUnlocked && "text-muted-foreground")}>{achievement.title}</p>
        <p className="text-xs text-muted-foreground">{achievement.description}</p>
      </div>
      <div className="w-24 shrink-0 text-right text-xs tabular-nums text-muted-foreground">
        {achievement.unlockedOnUtc ? (
          <LocalTime value={achievement.unlockedOnUtc} pattern="MMM d, yyyy" />
        ) : (
          <div className="flex flex-col items-end gap-1.5">
            <span>
              {formatNumber(Math.floor(Math.max(0, Math.min(achievement.current, achievement.target))))}/
              {formatNumber(achievement.target)}
            </span>
            <ProgressBar value={achievement.current} max={achievement.target} label={achievement.title} />
          </div>
        )}
      </div>
    </li>
  );
};
