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

variable "backup_retention_days" {
  type = number
}

variable "log_retention_days" {
  type = number
}

variable "secret_names" {
  type = set(string)
}
