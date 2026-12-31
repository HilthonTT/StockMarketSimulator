export const APP_URL =
  process.env.NEXT_PUBLIC_APP_URL || "http://localhost:3000";

export const ACCESS_TOKEN = "access_token_key";
export const REFRESH_TOKEN = "refresh_token_key";

export const SERVER_URL =
  process.env.NEXT_PUBLIC_SERVER_URL || "http://localhost:5000";

export const PAGE_SIZE = 25;

/**
 * What server-side code calls. INTERNAL_SERVER_URL lets it reach the API over a private network instead of its
 * public address; it isn't NEXT_PUBLIC_, so browsers always use SERVER_URL.
 */
export const API_URL = process.env.INTERNAL_SERVER_URL || SERVER_URL;

/** Cash every new account starts with (`Budget.InitialBudgetAmount` in the API). */
export const STARTING_CASH = 5000;
