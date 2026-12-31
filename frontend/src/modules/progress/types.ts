export type Challenge = {
  code: string;
  title: string;
  description: string;
  current: number;
  target: number;
  xp: number;
  completed: boolean;
};

export type Achievement = {
  code: string;
  title: string;
  description: string;
  current: number;
  target: number;
  xp: number;
  unlockedOnUtc: string | null;
};

export type ProgressResponse = {
  xp: number;
  level: number;
  xpIntoLevel: number;
  xpForNextLevel: number;
  streakDays: number;
  tradedToday: boolean;
  challengesResetOnUtc: string;
  challenges: Challenge[];
  achievements: Achievement[];
  stats: {
    trades: number;
    sales: number;
    profitableSales: number;
    /** Share of sales closed at a profit (0..1); null before the first sale. */
    winRate: number | null;
    realizedProfit: number;
    bestSale: number;
  };
};
