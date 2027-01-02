data "aws_caller_identity" "current" {}
data "aws_partition" "current" {}
data "aws_region" "current" {}

locals {
  account_id = data.aws_caller_identity.current.account_id
  partition  = data.aws_partition.current.partition

  # Principals in this account that are allowed sts:AssumeRole; require_mfa adds the MFA check.
  assume_role_policy = jsonencode({
    Version = "2012-10-17"
    Statement = [
      merge(
        {
          Effect    = "Allow"
          Principal = { AWS = "arn:${local.partition}:iam::${local.account_id}:root" }
          Action    = "sts:AssumeRole"
        },
        var.require_mfa ? { Condition = { Bool = { "aws:MultiFactorAuthPresent" = "true" } } } : {}
      )
    ]
  })

  view_only_policy_arn = "arn:${local.partition}:iam::aws:policy/job-function/ViewOnlyAccess"
}

# Read-only.
resource "aws_iam_role" "viewer" {
  name               = "${var.project}-viewer"
  assume_role_policy = local.assume_role_policy
}

resource "aws_iam_role_policy_attachment" "viewer" {
  role       = aws_iam_role.viewer.name
  policy_arn = local.view_only_policy_arn
}

# Read-only, plus start and stop of this project's servers.
resource "aws_iam_role" "developer" {
  name               = "${var.project}-developer"
  assume_role_policy = local.assume_role_policy
}

resource "aws_iam_role_policy_attachment" "developer_view" {
  role       = aws_iam_role.developer.name
  policy_arn = local.view_only_policy_arn
}

resource "aws_iam_role_policy" "developer_start_stop" {
  name = "start-stop-instances"
  role = aws_iam_role.developer.id

  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [
      {
        Effect    = "Allow"
        Action    = ["ec2:StartInstances", "ec2:StopInstances"]
        Resource  = "arn:${local.partition}:ec2:${data.aws_region.current.region}:${local.account_id}:instance/*"
        Condition = { StringEquals = { "aws:ResourceTag/Project" = var.project } }
      }
    ]
  })
}

# GitHub Actions user. Its access key is created by hand so it never enters state.
resource "aws_iam_user" "ci_ecr_push" {
  name = "ci-ecr-push"
}

resource "aws_iam_user_policy" "ci_ecr_push" {
  name = "ecr-push"
  user = aws_iam_user.ci_ecr_push.name

  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [
      {
        Sid      = "Login"
        Effect   = "Allow"
        Action   = "ecr:GetAuthorizationToken"
        Resource = "*"
      },
      {
        Sid    = "Push"
        Effect = "Allow"
        Action = [
          "ecr:BatchCheckLayerAvailability",
          "ecr:BatchGetImage",
          "ecr:InitiateLayerUpload",
          "ecr:UploadLayerPart",
          "ecr:CompleteLayerUpload",
          "ecr:PutImage",
        ]
        Resource = "arn:${local.partition}:ecr:${data.aws_region.current.region}:${local.account_id}:repository/${var.ecr_repository_prefix}/*"
      }
    ]
  })
}
