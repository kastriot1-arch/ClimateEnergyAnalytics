variable "name_prefix" {
  description = "Environment prefix for resource names, for example prod."
  type        = string
}

variable "vpc_cidr" {
  type = string
}

variable "public_subnet_cidr" {
  type = string
}

variable "availability_zone" {
  type = string
}

variable "postgres_node_port" {
  type    = number
  default = 30432
}
