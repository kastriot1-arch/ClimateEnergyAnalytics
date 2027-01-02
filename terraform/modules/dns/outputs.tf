output "fqdns" {
  value = { for name, record in aws_route53_record.this : name => record.fqdn }
}
