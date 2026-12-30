variable "subscription_id" {
  type = string
}

variable "service_plan_name" {
  type = string
}

variable "location" {
  type    = string
  default = "austriaeast"
}

variable "production_url" {
  type = string
}

variable "production_secrets" {
  type      = map(string)
  sensitive = true
}

variable "test_secrets" {
  type      = map(string)
  sensitive = true
}

variable "preprod_secrets" {
  type      = map(string)
  sensitive = true
}
