variable "region" {
  type    = string
  default = "eu-central-1"
}

variable "project" {
  type    = string
  default = "climate"
}

variable "ecr_repositories" {
  description = "Repository names under the project prefix. Chart repositories go here as charts/<name>."
  type        = set(string)
}

variable "cloudtrail_retention_days" {
  type = number
}

variable "require_mfa" {
  type    = bool
  default = true
}
