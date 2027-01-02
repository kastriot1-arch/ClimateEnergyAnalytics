output "nyx_public_ip" {
  value = module.server["nyx"].elastic_ip
}

output "private_ips" {
  value = { for name, server in module.server : name => server.private_ip }
}

output "private_dns_names" {
  value = module.dns.fqdns
}

output "instance_ids" {
  value = { for name, server in module.server : name => server.instance_id }
}
