# Known issues and follow-ups

These items were identified but intentionally left open, either because they need a product decision or because they belong to another part of the system.

## Build warnings

`dotnet build StockMarketSimulator.slnx` is warning-free, and so is `bun run lint` in `frontend/` (the React Compiler `set-state-in-effect` / `purity` warnings are fixed).

## Behaviour and design

- **Assigning the Admin role.** The outbox endpoints (`GET outbox/failures`, `POST outbox/{schema}/redrive`) need the new `ManageOutbox` permission, which only the `Admin` role has. There's no API to grant `Admin`; insert a row into `users.role_user` (`roles_id = 2`) for operators.
- **Rate limiting when Redis drops at runtime.** The global limiter now falls back to an in-process token bucket (same 100-token burst, 50/s refill) when Redis is unreachable, so requests keep flowing. While degraded, limits apply **per instance**, not cluster-wide.
- **Whole units only.** Positions hold whole shares or coins, so crypto priced far above the starting cash (BTC) isn't listed. Fractional quantities would need decimal quantities in `Position`, `Transaction` and `Order`, plus a migration.
- **News is in memory.** `MarketNewsStore` keeps the last 100 headlines per API instance and loses them on restart. The price effect of news is persisted, like every other tick.
- **Account value chart is approximate.** The API keeps no account snapshots, so the client values your *current* cash and holdings at each historical price. It doesn't replay past trades.
- **Integration events have no dead-letter queue.** After 5 failed attempts a message is logged with its body and dropped. Changing the arguments of the existing durable queue to add a DLX would make `QueueDeclare` fail on existing brokers.
- **Rate limiting behind a proxy.** `X-Forwarded-For` is trusted from loopback proxies only. A proxy on another host must be listed under `ForwardedHeaders:KnownProxies` or `ForwardedHeaders:KnownNetworks`, or anonymous calls through it share the proxy's bucket. List the Next.js server there too: it forwards the visitor's address for sign-in and registration, and without the entry all visitors share its sign-in limit. Authenticated calls are partitioned per user.
- **Lockout can be used to annoy.** Ten wrong passwords or codes lock an account for 15 minutes, so someone who knows an email address can keep its owner from signing in. The per-address limit slows this down, and a password reset lifts the lockout (except with two-factor sign-in on). A CAPTCHA would be the real fix.
- **Losing both the phone and the recovery codes locks the owner out.** There is no support flow; an operator has to clear `two_factor_enabled` and `two_factor_secret` in `users.users`.
- **Two-factor secrets are tied to one key.** Changing `TwoFactor:EncryptionKey` makes them unreadable; there is no key rotation.
- **Access tokens can't be revoked.** Logging out revokes the refresh tokens; an access token already issued stays valid for up to 15 minutes.
- **Usernames on the leaderboard are public** to every signed-in trader, including those of private profiles.
- **Network-level DDoS protection is ready but not switched on.** [`deploy/edge`](../deploy/edge/README.md) needs a Cloudflare account and a domain. Its configuration is validated, but it has never been applied to a real account. Without it, a flood that fills the server's network link takes the site down, whatever the application does.
- **Challenge days are UTC days.** Challenges and streaks roll over at midnight UTC, not at the player's midnight.
- **Seeded session on existing databases.** A database that existed before the market-universe migration starts every listing's session at its current price, so day changes begin at 0%. Fresh installs derive the session from the back-filled history.
