import type { Metadata } from "next";

import { ResetPasswordSection } from "@/modules/auth/ui/sections/reset-password-section";

export const metadata: Metadata = { title: "Choose a new password" };

const Page = () => <ResetPasswordSection />;

export default Page;
