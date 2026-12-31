import type { Metadata } from "next";

import { ForgotPasswordSection } from "@/modules/auth/ui/sections/forgot-password-section";

export const metadata: Metadata = { title: "Forgot password" };

const Page = () => <ForgotPasswordSection />;

export default Page;
