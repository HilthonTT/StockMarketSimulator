# Running behind Cloudflare

An application can't defend itself against a flood that fills its network link: the traffic has to be absorbed before it arrives. This setup does that in two ways.

- Visitors reach **Cloudflare's network**, which filters network and HTTP floods on every plan, including the free one.
- The server **opens no ports**. `cloudflared` dials out to Cloudflare, so there is no public address to attack around it.

You need a domain on Cloudflare, a server with Docker, and Terraform. Postgres, Redis, RabbitMQ and blob storage are not included: point `api.env` at yours, and keep them off the public internet too.

## Set up

1. Publish the images with the [CD workflow](../../docs/ci-cd.md). Set its repository variables first, because the web client bakes them in: `NEXT_PUBLIC_SERVER_URL=https://api.example.com` and `NEXT_PUBLIC_APP_URL=https://app.example.com`.
2. Create a Cloudflare API token that can edit Cloudflare Tunnel (account), and DNS, Zone Settings and Zone WAF (zone).
3. Create `terraform.tfvars`:

   ```hcl
   account_id   = "..."
   zone_id      = "..."
   app_hostname = "app.example.com"
   api_hostname = "api.example.com"
   ```

4. Apply it:

   ```bash
   export CLOUDFLARE_API_TOKEN=...
   terraform init
   terraform apply
   terraform output -raw tunnel_token
   ```

5. On the server, copy `.env.example` to `.env` and `api.env.example` to `api.env`, fill them in, [apply the migrations](../../docs/getting-started.md), then run `docker compose up -d`.
6. Block all inbound traffic except SSH in the server's firewall. If its address was public before, change it: attackers may know the old one.

The Terraform state contains the tunnel token. Keep it private, for example in an encrypted remote backend.

## During an attack

```bash
terraform apply -var under_attack=true
```

Every visitor of the web client then has to pass a browser check. Lower `requests_per_10_seconds` (200) if single addresses still get too much through. Set both back afterwards.

## What this doesn't cover

- The rules replace any rate-limiting or custom firewall rules already in the same zone. Import those first if you have them.
- A slow, distributed attack that looks like real visitors. The limits in the API and the challenge above are the tools for that.
