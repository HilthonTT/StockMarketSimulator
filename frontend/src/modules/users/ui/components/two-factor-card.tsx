"use client";

import { useState } from "react";
import { z } from "zod";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { CopyIcon, LoaderIcon } from "lucide-react";
import { QRCodeSVG } from "qrcode.react";
import { toast } from "sonner";

import { useTRPC } from "@/trpc/client";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardAction, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Form, FormControl, FormDescription, FormField, FormItem, FormLabel, FormMessage } from "@/components/ui/form";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";

import { DisableTwoFactorSchema, EnableTwoFactorSchema, SetUpTwoFactorSchema } from "../../schemas";
import type { TwoFactorSetup } from "../../types";

const LOW_RECOVERY_CODES = 3;

export const TwoFactorCard = () => {
  const trpc = useTRPC();
  const { data: status, isError } = useQuery(trpc.users.getTwoFactor.queryOptions());
  const [dialog, setDialog] = useState<"setup" | "disable" | null>(null);
  // Recovery codes are shown exactly once, so a stray click or Escape must not close them.
  const [mustSaveCodes, setMustSaveCodes] = useState(false);

  const close = () => {
    setMustSaveCodes(false);
    setDialog(null);
  };

  return (
    <Card>
      <CardHeader>
        <CardTitle>Two-factor sign-in</CardTitle>
        <CardDescription>Ask for a code from your phone as well as your password.</CardDescription>
        {status && (
          <CardAction>
            <Badge variant={status.enabled ? "default" : "outline"}>{status.enabled ? "On" : "Off"}</Badge>
          </CardAction>
        )}
      </CardHeader>
      <CardContent className="flex flex-wrap items-center justify-between gap-4">
        {isError ? (
          <p className="text-sm text-muted-foreground">Couldn&apos;t load this setting. Reload the page to try again.</p>
        ) : !status ? (
          <Skeleton className="h-9 w-full" />
        ) : status.enabled ? (
          <>
            <p className="text-sm text-muted-foreground">
              {status.recoveryCodesLeft} recovery {status.recoveryCodesLeft === 1 ? "code" : "codes"} left.
              {status.recoveryCodesLeft <= LOW_RECOVERY_CODES && " Turn it off and on again to get new ones."}
            </p>
            <Button variant="outline" onClick={() => setDialog("disable")}>
              Turn off
            </Button>
          </>
        ) : (
          <>
            <p className="text-sm text-muted-foreground">Works with any authenticator app.</p>
            <Button onClick={() => setDialog("setup")}>Set up</Button>
          </>
        )}
      </CardContent>

      <Dialog open={dialog !== null} onOpenChange={(open) => !open && !mustSaveCodes && close()}>
        <DialogContent className={mustSaveCodes ? "sm:max-w-md [&>button:last-child]:hidden" : "sm:max-w-md"}>
          {dialog === "setup" && <SetUp onEnabled={() => setMustSaveCodes(true)} onDone={close} />}
          {dialog === "disable" && <Disable onDone={close} />}
        </DialogContent>
      </Dialog>
    </Card>
  );
};

/** Password, then QR code and first code, then the recovery codes. */
const SetUp = ({ onEnabled, onDone }: { onEnabled: () => void; onDone: () => void }) => {
  const [setup, setSetup] = useState<TwoFactorSetup | null>(null);
  const [recoveryCodes, setRecoveryCodes] = useState<string[] | null>(null);

  if (recoveryCodes) {
    return <RecoveryCodes codes={recoveryCodes} onDone={onDone} />;
  }

  return setup ? (
    <ConfirmApp
      setup={setup}
      onEnabled={(codes) => {
        setRecoveryCodes(codes);
        onEnabled();
      }}
    />
  ) : (
    <ConfirmPassword onConfirmed={setSetup} />
  );
};

const ConfirmPassword = ({ onConfirmed }: { onConfirmed: (setup: TwoFactorSetup) => void }) => {
  const trpc = useTRPC();
  const form = useForm<z.infer<typeof SetUpTwoFactorSchema>>({
    resolver: zodResolver(SetUpTwoFactorSchema),
    defaultValues: { password: "" },
  });

  const setUp = useMutation(
    trpc.users.setUpTwoFactor.mutationOptions({
      onSuccess: onConfirmed,
      onError: (error) => form.setError("password", { message: error.message }),
    })
  );

  return (
    <>
      <DialogHeader>
        <DialogTitle>Confirm it&apos;s you</DialogTitle>
        <DialogDescription>Enter your password to set up two-factor sign-in.</DialogDescription>
      </DialogHeader>
      <Form {...form}>
        <form onSubmit={form.handleSubmit((values) => setUp.mutate(values))} className="flex flex-col gap-4" noValidate>
          <FormField
            control={form.control}
            name="password"
            render={({ field }) => (
              <FormItem>
                <FormLabel>Password</FormLabel>
                <FormControl>
                  <Input {...field} type="password" autoComplete="current-password" disabled={setUp.isPending} />
                </FormControl>
                <FormMessage />
              </FormItem>
            )}
          />
          <DialogFooter>
            <Button type="submit" disabled={setUp.isPending}>
              {setUp.isPending && <LoaderIcon className="animate-spin" />}
              Continue
            </Button>
          </DialogFooter>
        </form>
      </Form>
    </>
  );
};

const ConfirmApp = ({ setup, onEnabled }: { setup: TwoFactorSetup; onEnabled: (codes: string[]) => void }) => {
  const trpc = useTRPC();
  const queryClient = useQueryClient();
  const form = useForm<z.infer<typeof EnableTwoFactorSchema>>({
    resolver: zodResolver(EnableTwoFactorSchema),
    defaultValues: { code: "" },
  });

  const enable = useMutation(
    trpc.users.enableTwoFactor.mutationOptions({
      onSuccess: (codes) => {
        onEnabled(codes);
        void queryClient.invalidateQueries(trpc.users.getTwoFactor.queryFilter());
      },
      onError: (error) => form.setError("code", { message: error.message }),
    })
  );

  return (
    <>
      <DialogHeader>
        <DialogTitle>Scan this with your app</DialogTitle>
        <DialogDescription>Then enter the 6-digit code it shows.</DialogDescription>
      </DialogHeader>
      {/* Always black on white: many scanners can't read inverted codes. */}
      <div className="mx-auto rounded-lg border bg-white p-4">
        <QRCodeSVG value={setup.uri} size={176} title="QR code for your authenticator app" />
      </div>
      <div className="text-sm">
        <p className="text-muted-foreground">Can&apos;t scan it? Type this key into the app:</p>
        <p className="mt-1 font-mono break-all">{setup.secret.match(/.{1,4}/g)?.join(" ")}</p>
      </div>
      <Form {...form}>
        <form onSubmit={form.handleSubmit((values) => enable.mutate(values))} className="flex flex-col gap-4" noValidate>
          <FormField
            control={form.control}
            name="code"
            render={({ field }) => (
              <FormItem>
                <FormLabel>Code</FormLabel>
                <FormControl>
                  <Input
                    {...field}
                    inputMode="numeric"
                    autoComplete="one-time-code"
                    maxLength={6}
                    disabled={enable.isPending}
                  />
                </FormControl>
                <FormMessage />
              </FormItem>
            )}
          />
          <DialogFooter>
            <Button type="submit" disabled={enable.isPending}>
              {enable.isPending && <LoaderIcon className="animate-spin" />}
              Turn on
            </Button>
          </DialogFooter>
        </form>
      </Form>
    </>
  );
};

const RecoveryCodes = ({ codes, onDone }: { codes: string[]; onDone: () => void }) => {
  const copy = async () => {
    try {
      await navigator.clipboard.writeText(codes.join("\n"));
      toast.success("Recovery codes copied");
    } catch {
      toast.error("Couldn't copy the codes", { description: "Select and copy them by hand." });
    }
  };

  return (
    <>
      <DialogHeader>
        <DialogTitle>Save your recovery codes</DialogTitle>
        <DialogDescription>
          Two-factor sign-in is on. If you lose your phone, each of these codes signs you in once. They won&apos;t be
          shown again.
        </DialogDescription>
      </DialogHeader>
      <ul className="grid grid-cols-2 gap-x-4 gap-y-2 rounded-lg border p-4 font-mono text-xs">
        {codes.map((code) => (
          <li key={code}>{code}</li>
        ))}
      </ul>
      <DialogFooter>
        <Button variant="outline" onClick={copy}>
          <CopyIcon /> Copy
        </Button>
        <Button onClick={onDone}>I&apos;ve saved them</Button>
      </DialogFooter>
    </>
  );
};

const Disable = ({ onDone }: { onDone: () => void }) => {
  const trpc = useTRPC();
  const queryClient = useQueryClient();
  const form = useForm<z.infer<typeof DisableTwoFactorSchema>>({
    resolver: zodResolver(DisableTwoFactorSchema),
    defaultValues: { password: "", code: "" },
  });

  const disable = useMutation(
    trpc.users.disableTwoFactor.mutationOptions({
      onSuccess: async () => {
        await queryClient.invalidateQueries(trpc.users.getTwoFactor.queryFilter());
        toast.success("Two-factor sign-in is off");
        onDone();
      },
      onError: (error) => form.setError("root", { message: error.message }),
    })
  );

  return (
    <>
      <DialogHeader>
        <DialogTitle>Turn off two-factor sign-in?</DialogTitle>
        <DialogDescription>Your password alone will be enough to log in.</DialogDescription>
      </DialogHeader>
      <Form {...form}>
        <form onSubmit={form.handleSubmit((values) => disable.mutate(values))} className="flex flex-col gap-4" noValidate>
          <FormField
            control={form.control}
            name="password"
            render={({ field }) => (
              <FormItem>
                <FormLabel>Password</FormLabel>
                <FormControl>
                  <Input {...field} type="password" autoComplete="current-password" disabled={disable.isPending} />
                </FormControl>
                <FormMessage />
              </FormItem>
            )}
          />
          <FormField
            control={form.control}
            name="code"
            render={({ field }) => (
              <FormItem>
                <FormLabel>Code</FormLabel>
                <FormControl>
                  <Input {...field} autoComplete="one-time-code" disabled={disable.isPending} />
                </FormControl>
                <FormDescription>From your authenticator app, or a recovery code.</FormDescription>
                <FormMessage />
              </FormItem>
            )}
          />
          {form.formState.errors.root && (
            <p role="alert" className="text-sm font-medium">
              {form.formState.errors.root.message}
            </p>
          )}
          <DialogFooter>
            <Button type="submit" disabled={disable.isPending}>
              {disable.isPending && <LoaderIcon className="animate-spin" />}
              Turn off
            </Button>
          </DialogFooter>
        </form>
      </Form>
    </>
  );
};
