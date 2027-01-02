variable "zone_name" {
  type = string
}

variable "vpc_id" {
  type = string
}

variable "records" {
  description = "Host name to private IP."
  type        = map(string)
}
