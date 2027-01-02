variable "region" {
  type    = string
  default = "eu-central-1"
}

variable "project" {
  type    = string
  default = "climate"
}

variable "environment" {
  type = string

  validation {
    condition     = contains(["dev", "prod"], var.environment)
    error_message = "environment must be dev or prod."
  }
}

variable "servers" {
  type = map(object({
    instance_type          = string
    volume_size_gb         = number
    elastic_ip             = bool
    termination_protection = bool
    secrets                = list(string)
  }))
}

variable "ssh_public_key" {
  description = "Admin SSH public key. Set in the git-ignored local.auto.tfvars."
  type        = string

  validation {
    condition     = can(regex("^(ssh-ed25519|ssh-rsa) ", var.ssh_public_key))
    error_message = "Give a public key line starting with ssh-ed25519 or ssh-rsa."
  }
}
