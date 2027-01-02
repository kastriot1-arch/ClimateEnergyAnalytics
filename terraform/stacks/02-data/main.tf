terraform {
  required_version = "~> 1.17.0"

  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 6.75.0"
    }
  }
}

provider "aws" {
  region = var.region

  default_tags {
    tags = {
      Project     = var.project
      Environment = var.environment
      ManagedBy   = "terraform"
    }
  }
}

data "aws_caller_identity" "current" {}

locals {
  bucket_prefix = "${var.environment}-${var.project}"
  account_id    = data.aws_caller_identity.current.account_id
}

module "backups" {
  source = "../../../modules/s3"

  bucket_name                = "${local.bucket_prefix}-backups-${local.account_id}"
  expiration_days            = var.backup_retention_days
  noncurrent_expiration_days = 7
}

module "logs" {
  source = "../../../modules/s3"

  bucket_name                = "${local.bucket_prefix}-logs-${local.account_id}"
  expiration_days            = var.log_retention_days
  noncurrent_expiration_days = 1
}

# Empty containers only. Values are set by hand so they never enter Git or state.
resource "aws_secretsmanager_secret" "this" {
  for_each = var.secret_names

  name                    = "${var.environment}/${var.project}/${each.value}"
  recovery_window_in_days = 7
}
