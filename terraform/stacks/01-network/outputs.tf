output "vpc_id" {
  value = module.network.vpc_id
}

output "public_subnet_id" {
  value = module.network.public_subnet_id
}

output "nyx_security_group_id" {
  value = module.network.nyx_security_group_id
}

output "erebus_security_group_id" {
  value = module.network.erebus_security_group_id
}
