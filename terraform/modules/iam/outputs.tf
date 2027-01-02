output "developer_role_arn" {
  value = aws_iam_role.developer.arn
}

output "viewer_role_arn" {
  value = aws_iam_role.viewer.arn
}

output "ci_user_name" {
  value = aws_iam_user.ci_ecr_push.name
}

output "db_tunnel_document_name" {
  value = aws_ssm_document.db_tunnel.name
}
