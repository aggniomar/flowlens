# Attach what already exists in Azure instead of creating it again.
locals {
  group_id = "/subscriptions/${var.subscription_id}/resourceGroups/flowlens-rg"
}

import {
  to = azurerm_resource_group.main
  id = local.group_id
}

import {
  to = azurerm_service_plan.main
  id = "${local.group_id}/providers/Microsoft.Web/serverFarms/${var.service_plan_name}"
}

import {
  to = module.production.azurerm_linux_web_app.this
  id = "${local.group_id}/providers/Microsoft.Web/sites/flowlens-og"
}
