variable "account_id" {
  description = "Cloudflare account ID."
  type        = string
}

variable "zone_id" {
  description = "ID of the Cloudflare zone (domain) that holds both host names."
  type        = string
}

variable "app_hostname" {
  description = "Where the web client is served, e.g. app.example.com."
  type        = string
}

variable "api_hostname" {
  description = "Where the API is served, e.g. api.example.com."
  type        = string
}

variable "requests_per_10_seconds" {
  description = "Requests one address may make in 10 seconds before it is blocked."
  type        = number
  default     = 200
}

variable "under_attack" {
  description = "Set to true during an attack to challenge every visitor of the web client."
  type        = bool
  default     = false
}
