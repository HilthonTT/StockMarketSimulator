export type TwoFactorStatus = { enabled: boolean; recoveryCodesLeft: number };

/** `uri` is the same secret as an otpauth:// address, shown as a QR code. */
export type TwoFactorSetup = { secret: string; uri: string };
