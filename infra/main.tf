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
