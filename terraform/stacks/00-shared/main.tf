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

# Account-wide resources. Apply from one environment only (prod): the names are unique.
data "aws_caller_identity" "current" {}
data "aws_partition" "current" {}

locals {
  account_id = data.aws_caller_identity.current.account_id
  trail_name = "${var.project}-trail"
  trail_arn  = "arn:${data.aws_partition.current.partition}:cloudtrail:${var.region}:${local.account_id}:trail/${local.trail_name}"

  cloudtrail_bucket_name = "${var.project}-cloudtrail-${local.account_id}"
  cloudtrail_bucket_arn  = "arn:${data.aws_partition.current.partition}:s3:::${local.cloudtrail_bucket_name}"
}

module "ecr" {
  source = "../../../modules/ecr"

  repository_names = [for name in var.ecr_repositories : "${var.project}/${name}"]
}

module "iam" {
  source = "../../../modules/iam"

  project               = var.project
  ecr_repository_prefix = var.project
  require_mfa           = var.require_mfa

  tunnel_instance_name = "prod-nyx"
  database_host        = "erebus.internal"
  database_port        = 30432
}

module "cloudtrail_bucket" {
  source = "../../../modules/s3"

  bucket_name                = local.cloudtrail_bucket_name
  expiration_days            = var.cloudtrail_retention_days
  noncurrent_expiration_days = 1

  policy_statements = [
    {
      Sid       = "CloudTrailAclCheck"
      Effect    = "Allow"
      Principal = { Service = "cloudtrail.amazonaws.com" }
      Action    = "s3:GetBucketAcl"
      Resource  = local.cloudtrail_bucket_arn
      Condition = { StringEquals = { "aws:SourceArn" = local.trail_arn } }
    },
    {
      Sid       = "CloudTrailWrite"
      Effect    = "Allow"
      Principal = { Service = "cloudtrail.amazonaws.com" }
      Action    = "s3:PutObject"
      Resource  = "${local.cloudtrail_bucket_arn}/AWSLogs/${local.account_id}/*"
      Condition = {
        StringEquals = {
          "aws:SourceArn" = local.trail_arn
          "s3:x-amz-acl"  = "bucket-owner-full-control"
        }
      }
    }
  ]
}

resource "aws_cloudtrail" "this" {
  name                          = local.trail_name
  s3_bucket_name                = module.cloudtrail_bucket.bucket_name
  is_multi_region_trail         = true
  include_global_service_events = true
  enable_log_file_validation    = true

  # The bucket policy must exist before the trail is created.
  depends_on = [module.cloudtrail_bucket]
}
