import type { Metadata } from "next";

import { ProgressView } from "@/modules/progress/ui/views/progress-view";

import { getQueryClient, HydrateClient, trpc } from "@/trpc/server";

export const metadata: Metadata = { title: "Progress" };

const Page = async () => {
  await getQueryClient().prefetchQuery(trpc.progress.get.queryOptions());

  return (
    <HydrateClient>
      <ProgressView />
    </HydrateClient>
  );
};

export default Page;
