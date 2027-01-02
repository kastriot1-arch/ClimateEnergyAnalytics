output "backup_bucket_name" {
  value = module.backups.bucket_name
}

output "log_bucket_name" {
  value = module.logs.bucket_name
}

output "secret_arns" {
  value = { for name, secret in aws_secretsmanager_secret.this : name => secret.arn }
}
