variable "name" {
  description = "Server name with environment prefix, for example prod-nyx."
  type        = string
}

variable "instance_type" {
  type = string
}

variable "ami_id" {
  type = string
}

variable "subnet_id" {
  type = string
}

variable "security_group_id" {
  type = string
}

variable "key_name" {
  type = string
}

variable "volume_size_gb" {
  type = number
}

variable "policy_json" {
  description = "IAM policy for the server's role."
  type        = string
}

variable "elastic_ip" {
  type    = bool
  default = false
}

variable "termination_protection" {
  type    = bool
  default = false
}
