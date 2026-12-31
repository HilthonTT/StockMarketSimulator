import { z } from "zod";

export const PasswordSchema = z
  .string()
  .min(8, { message: "Use at least 8 characters" })
  .max(128, { message: "Use at most 128 characters" })
  .refine((val) => /[a-z]/.test(val), { message: "Add a lowercase letter" })
  .refine((val) => /[A-Z]/.test(val), { message: "Add an uppercase letter" })
  .refine((val) => /\d/.test(val), { message: "Add a number" })
  .refine((val) => /[^a-zA-Z0-9]/.test(val), { message: "Add a special character (e.g. !, #, ?)" });

export const LoginSchema = z.object({
  email: z.string().trim().email({ message: "Enter a valid email address" }),
  password: z.string().min(1, { message: "Enter your password" }).max(128),
  /** From an authenticator app, or a recovery code. Only for accounts with two-factor sign-in. */
  twoFactorCode: z.string().trim().max(32).optional(),
});

export const ForgotPasswordSchema = LoginSchema.pick({ email: true });

/** Sent to the API. */
export const ResetPasswordSchema = z.object({
  token: z.string().min(1).max(128),
  newPassword: PasswordSchema,
});

/** The form adds a confirmation field that never leaves the browser. */
export const ResetPasswordFormSchema = z
  .object({ newPassword: PasswordSchema, confirmPassword: z.string() })
  .refine((values) => values.newPassword === values.confirmPassword, {
    message: "Passwords don't match",
    path: ["confirmPassword"],
  });

export const RegisterSchema = z.object({
  username: z.string().trim().min(1, { message: "Choose a username" }).max(50),
  email: z.string().trim().email({ message: "Enter a valid email address" }),
  password: PasswordSchema,
});
