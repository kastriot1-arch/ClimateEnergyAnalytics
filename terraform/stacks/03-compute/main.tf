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
data "aws_partition" "current" {}

# 01-network and 02-data must be applied first: their resources are looked up by name.
data "aws_vpc" "this" {
  tags = { Name = "${var.environment}-vpc" }
}

data "aws_subnet" "public" {
  vpc_id = data.aws_vpc.this.id
  tags   = { Name = "${var.environment}-public" }
}

data "aws_security_group" "server" {
  for_each = var.servers

  vpc_id = data.aws_vpc.this.id
  name   = "${var.environment}-${each.key}"
}

data "aws_secretsmanager_secret" "this" {
  for_each = toset(flatten([for s in var.servers : s.secrets]))

  name = "${var.environment}/${var.project}/${each.value}"
}

# Latest Ubuntu 24.04 LTS (x86_64) published by Canonical.
data "aws_ssm_parameter" "ubuntu" {
  name = "/aws/service/canonical/ubuntu/server/24.04/stable/current/amd64/hvm/ebs-gp3/ami-id"
}

locals {
  partition  = data.aws_partition.current.partition
  account_id = data.aws_caller_identity.current.account_id
  s3_arn     = "arn:${local.partition}:s3:::${var.environment}-${var.project}"
  backup_arn = "${local.s3_arn}-backups-${local.account_id}"
  log_arn    = "${local.s3_arn}-logs-${local.account_id}"
}

resource "aws_key_pair" "admin" {
  key_name   = "${var.environment}-admin"
  public_key = var.ssh_public_key
}

module "server" {
  source   = "../../../modules/compute"
  for_each = var.servers

  name                   = "${var.environment}-${each.key}"
  instance_type          = each.value.instance_type
  volume_size_gb         = each.value.volume_size_gb
  elastic_ip             = each.value.elastic_ip
  termination_protection = each.value.termination_protection
  ami_id                 = data.aws_ssm_parameter.ubuntu.insecure_value
  subnet_id              = data.aws_subnet.public.id
  security_group_id      = data.aws_security_group.server[each.key].id
  key_name               = aws_key_pair.admin.key_name

  policy_json = jsonencode({
    Version = "2012-10-17"
    Statement = [
      {
        Sid      = "EcrLogin"
        Effect   = "Allow"
        Action   = "ecr:GetAuthorizationToken"
        Resource = "*"
      },
      {
        Sid      = "EcrPull"
        Effect   = "Allow"
        Action   = ["ecr:BatchCheckLayerAvailability", "ecr:BatchGetImage", "ecr:GetDownloadUrlForLayer"]
        Resource = "arn:${local.partition}:ecr:${var.region}:${local.account_id}:repository/${var.project}/*"
      },
      {
        Sid      = "Backups"
        Effect   = "Allow"
        Action   = ["s3:GetObject", "s3:PutObject"]
        Resource = "${local.backup_arn}/*"
      },
      {
        Sid      = "ListBackups"
        Effect   = "Allow"
        Action   = "s3:ListBucket"
        Resource = local.backup_arn
      },
      {
        Sid      = "ShipLogs"
        Effect   = "Allow"
        Action   = "s3:PutObject"
        Resource = "${local.log_arn}/*"
      },
      {
        Sid      = "ReadSecrets"
        Effect   = "Allow"
        Action   = ["secretsmanager:DescribeSecret", "secretsmanager:GetSecretValue"]
        Resource = [for name in each.value.secrets : data.aws_secretsmanager_secret.this[name].arn]
      }
    ]
  })
}

module "dns" {
  source = "../../../modules/dns"

  zone_name = "internal"
  vpc_id    = data.aws_vpc.this.id
  records   = { for name, server in module.server : name => server.private_ip }
}
