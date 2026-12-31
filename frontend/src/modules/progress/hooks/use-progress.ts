"use client";

import { useEffect, useRef } from "react";
import { useQuery } from "@tanstack/react-query";
import { toast } from "sonner";

import { useTRPC } from "@/trpc/client";

import type { ProgressResponse } from "../types";

/** Rewards are granted in the background a few seconds after a trade, so progress is re-read regularly. */
const POLL_MS = 10_000;

export function useProgress() {
  const trpc = useTRPC();

  return useQuery(trpc.progress.get.queryOptions(undefined, { refetchInterval: POLL_MS }));
}

/** Mounted once in the app shell: celebrates levels, achievements and challenges as they are earned. */
export function useProgressNotifications() {
  const { data } = useProgress();
  const previous = useRef<ProgressResponse | null>(null);

  useEffect(() => {
    if (!data) {
      return;
    }

    const before = previous.current;
    previous.current = data;

    if (!before) {
      return;
    }

    const wasUnlocked = new Set(before.achievements.filter((a) => a.unlockedOnUtc).map((a) => a.code));

    for (const achievement of data.achievements) {
      if (achievement.unlockedOnUtc && !wasUnlocked.has(achievement.code)) {
        toast.success(`Achievement: ${achievement.title}`, {
          description: `${achievement.description}. +${achievement.xp} XP`,
        });
      }
    }

    for (const challenge of data.challenges) {
      // Only a challenge seen unfinished counts: at midnight the whole set changes.
      const wasOpen = before.challenges.some((c) => c.code === challenge.code && !c.completed);

      if (challenge.completed && wasOpen) {
        toast.success(`Challenge done: ${challenge.title}`, { description: `+${challenge.xp} XP` });
      }
    }

    if (data.level > before.level) {
      toast.success(`Level ${data.level}`, { description: "You levelled up." });
    }
  }, [data]);
}
