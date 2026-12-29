variable "name" {
  type = string
}

variable "resource_group_name" {
  type = string
}

variable "location" {
  type = string
}

variable "service_plan_id" {
  type = string
}

variable "frontend_url" {
  description = "Public address, without a final slash. Empty = <name>.azurewebsites.net."
  type        = string
  default     = null
}

variable "always_on" {
  type = bool
}

variable "health_check_path" {
  description = "null = no regular check, so the site can fall asleep."
  type        = string
  default     = null
}

variable "secrets" {
  type      = map(string)
  sensitive = true
}
