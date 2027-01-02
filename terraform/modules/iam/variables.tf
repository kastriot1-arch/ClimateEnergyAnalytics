variable "project" {
  description = "Prefix for role names and value of the Project tag."
  type        = string
}

variable "ecr_repository_prefix" {
  description = "The CI user may push only to repositories under this prefix."
  type        = string
}

variable "require_mfa" {
  description = "Require MFA to assume the developer and viewer roles."
  type        = bool
  default     = true
}

variable "tunnel_instance_name" {
  description = "Name tag of the server teammates may tunnel through."
  type        = string
}

variable "database_host" {
  type = string
}

variable "database_port" {
  type = number
}
