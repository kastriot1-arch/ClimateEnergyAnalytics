output "vpc_id" {
  value = aws_vpc.this.id
}

output "public_subnet_id" {
  value = aws_subnet.public.id
}

output "nyx_security_group_id" {
  value = aws_security_group.nyx.id
}

output "erebus_security_group_id" {
  value = aws_security_group.erebus.id
}
