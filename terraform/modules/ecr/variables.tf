variable "repository_names" {
  description = "Full repository names, for example climate/api."
  type        = set(string)
}

variable "keep_image_count" {
  description = "Number of most recent images kept in each repository."
  type        = number
  default     = 10
}
