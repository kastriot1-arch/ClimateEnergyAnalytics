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
      Environment = "shared"
      ManagedBy   = "terraform"
    }
  }
}

# Creates the state bucket. Its own state stays local (git-ignored).
data "aws_caller_identity" "current" {}

module "state_bucket" {
  source = "../modules/s3"

  bucket_name = "${var.project}-tfstate-${data.aws_caller_identity.current.account_id}"
}
