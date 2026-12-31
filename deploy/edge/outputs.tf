output "tunnel_token" {
  description = "Put this in .env as TUNNEL_TOKEN. Whoever has it can receive the site's traffic."
  value       = data.cloudflare_zero_trust_tunnel_cloudflared_token.origin.token
  sensitive   = true
}
