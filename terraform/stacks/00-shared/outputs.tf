output "ecr_repository_urls" {
  value = module.ecr.repository_urls
}

output "developer_role_arn" {
  value = module.iam.developer_role_arn
}

output "viewer_role_arn" {
  value = module.iam.viewer_role_arn
}

output "ci_user_name" {
  value = module.iam.ci_user_name
}

output "db_tunnel_document_name" {
  value = module.iam.db_tunnel_document_name
}
