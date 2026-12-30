provider "azurerm" {
  features {}
  subscription_id = var.subscription_id
}

# The group was created in Spain Central, its resources in Austria East.
# Changing the group's location would make Terraform recreate it.
resource "azurerm_resource_group" "main" {
  name     = "flowlens-rg"
  location = "spaincentral"
}

resource "azurerm_service_plan" "main" {
  name                = var.service_plan_name
  resource_group_name = azurerm_resource_group.main.name
  location            = var.location
  os_type             = "Linux"
  sku_name            = "B1"
}

module "production" {
  source = "./modules/site"

  name                = "flowlens-og"
  resource_group_name = azurerm_resource_group.main.name
  location            = var.location
  service_plan_id     = azurerm_service_plan.main.id
  frontend_url        = var.production_url
  always_on           = true
  health_check_path   = "/health"
  secrets             = var.production_secrets
}

# Production keeps its own secrets. These are only for the two new sites.
resource "random_bytes" "data_protection" {
  for_each = toset(["test", "preprod"])
  length   = 48
}

resource "random_bytes" "jwt" {
  for_each = toset(["test", "preprod"])
  length   = 48
}

# No Always On and no health check: without visitors, these sites and their databases can sleep.
module "test" {
  source = "./modules/site"

  name                = "flowlens-og-test"
  resource_group_name = azurerm_resource_group.main.name
  location            = var.location
  service_plan_id     = azurerm_service_plan.main.id
  always_on           = false

  secrets = merge(var.test_secrets, {
    DataProtection__Secret = random_bytes.data_protection["test"].base64
    Jwt__SigningKey        = random_bytes.jwt["test"].base64
  })
}

module "preprod" {
  source = "./modules/site"

  name                = "flowlens-og-preprod"
  resource_group_name = azurerm_resource_group.main.name
  location            = var.location
  service_plan_id     = azurerm_service_plan.main.id
  always_on           = false

  secrets = merge(var.preprod_secrets, {
    DataProtection__Secret = random_bytes.data_protection["preprod"].base64
    Jwt__SigningKey        = random_bytes.jwt["preprod"].base64
  })
}
