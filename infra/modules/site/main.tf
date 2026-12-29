locals {
  url = coalesce(var.frontend_url, "https://${var.name}.azurewebsites.net")
}

resource "azurerm_linux_web_app" "this" {
  name                = var.name
  resource_group_name = var.resource_group_name
  location            = var.location
  service_plan_id     = var.service_plan_id

  https_only              = true
  client_affinity_enabled = false

  # GitHub Actions deploys with the publish profile: it needs this one.
  webdeploy_publish_basic_authentication_enabled = true
  ftp_publish_basic_authentication_enabled       = false

  site_config {
    always_on                         = var.always_on
    health_check_path                 = var.health_check_path
    health_check_eviction_time_in_min = var.health_check_path == null ? null : 10
    ftps_state                        = "FtpsOnly"
    http2_enabled                     = false
    use_32_bit_worker                 = true
    minimum_tls_version               = "1.2"

    application_stack {
      docker_registry_url = "https://ghcr.io"
      docker_image_name   = "aggniomar/flowlens:main"
    }
  }

  app_settings = merge({
    WEBSITES_PORT                       = "10000"
    WEBSITES_ENABLE_APP_SERVICE_STORAGE = "false"
    BackgroundJobs__WorkerCount         = "2"
    App__FrontendUrl                    = local.url
  }, var.secrets)

  lifecycle {
    # The image belongs to GitHub Actions. Without this line,
    # Terraform would put an old version back online.
    ignore_changes = [site_config[0].application_stack]
  }
}
