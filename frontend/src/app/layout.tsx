import type { Metadata } from "next";
import { headers } from "next/headers";
import { Geist } from "next/font/google";
import { SessionProvider } from "next-auth/react";
import { NuqsAdapter } from "nuqs/adapters/next/app";
import "./globals.css";

import { auth } from "@/modules/auth/auth";

import { cn } from "@/lib/utils";
import { ThemeProvider } from "@/components/providers/theme-provider";
import { Toaster } from "@/components/ui/sonner";
import { TRPCReactProvider } from "@/trpc/client";

const geist = Geist({
  subsets: ["latin"],
  variable: "--font-geist",
});

export const metadata: Metadata = {
  title: {
    default: "StockMarketSimulator · Paper trading for stocks & crypto",
    template: "%s · StockMarketSimulator",
  },
  description:
    "Paper-trade stocks and crypto with $5,000 of virtual cash: live simulated prices, limit and stop orders, market news and a leaderboard.",
  keywords: [
    "stock market simulator",
    "paper trading",
    "investment simulator",
    "trading practice",
    "learn stock trading",
    "virtual trading",
    "simulate investing",
    "risk-free trading",
    "stock trading game",
    "portfolio simulation",
  ],
  authors: [{ name: "Hilthon", url: "https://hilthon.vercel.app" }],
  applicationName: "StockMarketSimulator",
};

export default async function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  const session = await auth();
  // Set per request by proxy.ts; the theme script is inline, so the CSP needs it.
  const nonce = (await headers()).get("x-nonce") ?? undefined;

  return (
    <SessionProvider session={session}>
      <html lang="en" suppressHydrationWarning>
        <body className={cn("antialiased", geist.variable)}>
          <ThemeProvider
            attribute="class"
            defaultTheme="dark"
            enableSystem
            nonce={nonce}
            disableTransitionOnChange
          >
            <NuqsAdapter>
              <TRPCReactProvider>
                <Toaster offset={{ bottom: 52 }} mobileOffset={{ bottom: 52 }} />
                {children}
              </TRPCReactProvider>
            </NuqsAdapter>
          </ThemeProvider>
        </body>
      </html>
    </SessionProvider>
  );
}
