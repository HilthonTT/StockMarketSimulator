"use client";

import { useState } from "react";
import { AlertCircleIcon, LoaderIcon } from "lucide-react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { InputOTP, InputOTPGroup, InputOTPSlot } from "@/components/ui/input-otp";
import { Label } from "@/components/ui/label";

const CODE_LENGTH = 6;

interface TwoFactorStepProps {
  error: string | null;
  isPending: boolean;
  onSubmit: (code: string) => void;
  onBack: () => void;
}

/** Second step of signing in: a code from the authenticator app, or a recovery code. */
export const TwoFactorStep = ({ error, isPending, onSubmit, onBack }: TwoFactorStepProps) => {
  const [code, setCode] = useState("");
  const [isRecovery, setIsRecovery] = useState(false);

  // The fields stay enabled while pending: a disabled field loses focus and can't take it on mount.
  const submit = (value: string) => {
    if (isPending) {
      return;
    }

    onSubmit(value);
    // Every code works once, so a rejected one is never worth resending.
    setCode("");
  };

  return (
    <form
      className="flex flex-col gap-6"
      onSubmit={(event) => {
        event.preventDefault();
        if (code.trim()) {
          submit(code);
        }
      }}
    >
      <div className="flex flex-col gap-1">
        <h1 className="text-3xl font-semibold tracking-tight">Two-factor sign-in</h1>
        <p className="text-sm text-muted-foreground">
          {isRecovery
            ? "Enter one of the recovery codes you saved. Each works once."
            : "Enter the 6-digit code from your authenticator app."}
        </p>
      </div>

      {error && (
        <Alert variant="destructive">
          <AlertCircleIcon />
          <AlertDescription>{error}</AlertDescription>
        </Alert>
      )}

      <div className="flex flex-col gap-2">
        <Label htmlFor="two-factor-code">{isRecovery ? "Recovery code" : "Code"}</Label>
        {isRecovery ? (
          <Input
            id="two-factor-code"
            value={code}
            onChange={(event) => setCode(event.target.value)}
            placeholder="XXXX-XXXX-XXXX-XXXX"
            autoComplete="off"
            autoFocus
            maxLength={32}
          />
        ) : (
          <InputOTP
            id="two-factor-code"
            maxLength={CODE_LENGTH}
            pattern="^\d+$"
            value={code}
            onChange={setCode}
            onComplete={submit}
            autoComplete="one-time-code"
            autoFocus
          >
            <InputOTPGroup className="w-full">
              {Array.from({ length: CODE_LENGTH }, (_, index) => (
                <InputOTPSlot key={index} index={index} className="h-12 w-full text-lg font-medium" />
              ))}
            </InputOTPGroup>
          </InputOTP>
        )}
      </div>

      <Button type="submit" size="lg" disabled={isPending || !code.trim()}>
        {isPending && <LoaderIcon className="animate-spin" />}
        Continue
      </Button>

      <div className="flex justify-between text-sm">
        <button type="button" className="cursor-pointer text-muted-foreground hover:text-foreground" onClick={onBack}>
          Back
        </button>
        <button
          type="button"
          className="cursor-pointer font-medium underline underline-offset-4"
          onClick={() => {
            setIsRecovery((current) => !current);
            setCode("");
          }}
        >
          {isRecovery ? "Use your authenticator app" : "Use a recovery code"}
        </button>
      </div>
    </form>
  );
};
