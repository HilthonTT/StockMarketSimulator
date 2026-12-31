"use client";

import Link from "next/link";
import { useState } from "react";
import { z } from "zod";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation } from "@tanstack/react-query";
import { AlertCircleIcon, LoaderIcon } from "lucide-react";

import { useHydrated } from "@/hooks/use-hydrated";
import { useTRPC } from "@/trpc/client";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Form, FormControl, FormField, FormItem, FormLabel, FormMessage } from "@/components/ui/form";
import { Input } from "@/components/ui/input";

import { ResetPasswordFormSchema } from "../../schemas";

const FIELDS = [
  { name: "newPassword", label: "New password" },
  { name: "confirmPassword", label: "Confirm new password" },
] as const;

export const ResetPasswordSection = () => {
  const hydrated = useHydrated();

  // The token comes after the "#", which browsers keep to themselves, so only the client can read it.
  if (!hydrated) {
    return null;
  }

  const token = new URLSearchParams(window.location.hash.slice(1)).get("token");

  return token ? (
    <ResetPasswordForm token={token} />
  ) : (
    <Message title="This link is incomplete" text="Open the link from the email again, or request a new one.">
      <Link href="/forgot-password">Request a new link</Link>
    </Message>
  );
};

const Message = ({ title, text, children }: { title: string; text: string; children: React.ReactNode }) => (
  <div className="flex flex-col gap-6">
    <div className="flex flex-col gap-1">
      <h1 className="text-3xl font-semibold tracking-tight">{title}</h1>
      <p className="text-sm text-muted-foreground">{text}</p>
    </div>
    <Button asChild size="lg">
      {children}
    </Button>
  </div>
);

const ResetPasswordForm = ({ token: initialToken }: { token: string }) => {
  const trpc = useTRPC();
  const [token] = useState(initialToken);

  const form = useForm<z.infer<typeof ResetPasswordFormSchema>>({
    resolver: zodResolver(ResetPasswordFormSchema),
    defaultValues: { newPassword: "", confirmPassword: "" },
  });

  const reset = useMutation(trpc.auth.resetPassword.mutationOptions());

  if (reset.isSuccess) {
    return (
      <Message title="Password changed" text="You've been signed out on every device. Log in with your new password.">
        <Link href="/login">Log in</Link>
      </Message>
    );
  }

  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-col gap-1">
        <h1 className="text-3xl font-semibold tracking-tight">Choose a new password</h1>
        <p className="text-sm text-muted-foreground">
          At least 8 characters with upper and lower case letters, a number and a symbol.
        </p>
      </div>

      {reset.error && (
        <Alert variant="destructive">
          <AlertCircleIcon />
          <AlertDescription>
            <span>
              {reset.error.message}{" "}
              <Link href="/forgot-password" className="underline underline-offset-4">
                Request a new link
              </Link>
            </span>
          </AlertDescription>
        </Alert>
      )}

      <Form {...form}>
        <form
          onSubmit={form.handleSubmit(({ newPassword }) => reset.mutate({ token, newPassword }))}
          className="flex flex-col gap-4"
          noValidate
        >
          {FIELDS.map(({ name, label }) => (
            <FormField
              key={name}
              control={form.control}
              name={name}
              render={({ field }) => (
                <FormItem>
                  <FormLabel>{label}</FormLabel>
                  <FormControl>
                    <Input {...field} type="password" autoComplete="new-password" disabled={reset.isPending} />
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />
          ))}
          <Button type="submit" size="lg" className="mt-2 w-full" disabled={reset.isPending}>
            {reset.isPending && <LoaderIcon className="animate-spin" />}
            Change password
          </Button>
        </form>
      </Form>
    </div>
  );
};
