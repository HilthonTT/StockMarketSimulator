"use client";

import { formatDistanceToNowStrict } from "date-fns";
import { CheckIcon } from "lucide-react";

import { cn, formatNumber, parseUtc } from "@/lib/utils";
import { Card, CardAction, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";

import { useProgress } from "../../hooks/use-progress";
import type { Challenge } from "../../types";
import { ProgressBar } from "./progress-bar";

export const DailyChallenges = ({ className }: { className?: string }) => {
  const { data, isError } = useProgress();

  if (isError && !data) {
    return null;
  }

  if (!data) {
    return <Skeleton className={cn("h-52 w-full rounded-lg", className)} />;
  }

  return (
    <Card className={className}>
      <CardHeader>
        <CardTitle>Today&apos;s challenges</CardTitle>
        <CardAction className="text-xs text-muted-foreground" suppressHydrationWarning>
          New in {formatDistanceToNowStrict(parseUtc(data.challengesResetOnUtc))}
        </CardAction>
      </CardHeader>
      <CardContent>
        <ul className="flex flex-col gap-4">
          {data.challenges.map((challenge) => (
            <ChallengeRow key={challenge.code} challenge={challenge} />
          ))}
        </ul>
      </CardContent>
    </Card>
  );
};

const ChallengeRow = ({ challenge }: { challenge: Challenge }) => (
  <li className="flex flex-col gap-1.5">
    <div className="flex items-baseline justify-between gap-3 text-sm">
      <span className={cn("font-medium", challenge.completed && "text-muted-foreground")}>{challenge.title}</span>
      {challenge.completed ? (
        <span className="inline-flex items-center gap-1 text-xs text-foreground">
          <CheckIcon className="size-3.5" aria-hidden="true" /> +{challenge.xp} XP
        </span>
      ) : (
        <span className="text-xs tabular-nums text-muted-foreground">{challenge.xp} XP</span>
      )}
    </div>
    <ProgressBar value={challenge.current} max={challenge.target} label={challenge.title} />
    <div className="flex justify-between gap-3 text-xs text-muted-foreground">
      <span>{challenge.description}</span>
      <span className="tabular-nums">
        {formatNumber(Math.min(challenge.current, challenge.target))}/{formatNumber(challenge.target)}
      </span>
    </div>
  </li>
);
