terraform {
  required_version = "~> 1.17"

  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 5.16"
    }
    random = {
      source  = "hashicorp/random"
      version = "~> 3.9"
    }
  }

  # The state holds secrets: private Azure storage, never Git.
  backend "azurerm" {
    resource_group_name  = "flowlens-tfstate-rg"
    storage_account_name = "flowlenstfstate5270"
    container_name       = "tfstate"
    key                  = "flowlens.tfstate"
    use_azuread_auth     = true
  }
}
