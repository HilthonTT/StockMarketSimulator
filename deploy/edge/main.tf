# Puts Cloudflare in front of the app. Its network absorbs floods (always-on DDoS protection is part of every
# plan), and the tunnel means the server opens no ports: there is no address left to attack directly.

terraform {
  required_version = ">= 1.9"

  required_providers {
    cloudflare = {
      source  = "cloudflare/cloudflare"
      version = "~> 5.30"
    }
  }
}

# Reads the API token from CLOUDFLARE_API_TOKEN.
provider "cloudflare" {}

locals {
  hosts = {
    (var.app_hostname) = "http://frontend:3000"
    (var.api_hostname) = "http://api:8080"
  }
}

resource "cloudflare_zero_trust_tunnel_cloudflared" "origin" {
  account_id = var.account_id
  name       = "stock-market-simulator"
  config_src = "cloudflare"
}

resource "cloudflare_zero_trust_tunnel_cloudflared_config" "origin" {
  account_id = var.account_id
  tunnel_id  = cloudflare_zero_trust_tunnel_cloudflared.origin.id

  config = {
    ingress = concat(
      [for host, service in local.hosts : { hostname = host, service = service }],
      [{ service = "http_status:404" }],
    )
  }
}

data "cloudflare_zero_trust_tunnel_cloudflared_token" "origin" {
  account_id = var.account_id
  tunnel_id  = cloudflare_zero_trust_tunnel_cloudflared.origin.id
}

resource "cloudflare_dns_record" "host" {
  for_each = local.hosts

  zone_id = var.zone_id
  name    = each.key
  type    = "CNAME"
  content = "${cloudflare_zero_trust_tunnel_cloudflared.origin.id}.cfargotunnel.com"
  proxied = true
  ttl     = 1
}

resource "cloudflare_zone_setting" "this" {
  for_each = {
    always_use_https = "on"
    min_tls_version  = "1.2"
    websockets       = "on" # The live price feed.
  }

  zone_id    = var.zone_id
  setting_id = each.key
  value      = each.value
}

# HTTP floods from single addresses. Sign-in has its own, stricter limit in the API. The 10 second windows are
# what the free plan allows.
resource "cloudflare_ruleset" "rate_limit" {
  zone_id = var.zone_id
  name    = "Request flood"
  kind    = "zone"
  phase   = "http_ratelimit"

  rules = [{
    ref         = "request_flood"
    description = "Too many requests from one address"
    expression  = "(not starts_with(http.request.uri.path, \"/_next/static/\"))"
    action      = "block"
    ratelimit = {
      characteristics     = ["ip.src", "cf.colo.id"]
      period              = 10
      requests_per_period = var.requests_per_10_seconds
      mitigation_timeout  = 10
    }
  }]
}

# Off until needed: makes every browser prove itself before it reaches the site. Only for the web client,
# because the API's callers can't show a challenge.
resource "cloudflare_ruleset" "under_attack" {
  zone_id = var.zone_id
  name    = "Under attack"
  kind    = "zone"
  phase   = "http_request_firewall_custom"

  rules = [{
    ref         = "challenge_everyone"
    description = "Challenge every visitor of the web client"
    expression  = "(http.host eq \"${var.app_hostname}\")"
    action      = "managed_challenge"
    enabled     = var.under_attack
  }]
}
