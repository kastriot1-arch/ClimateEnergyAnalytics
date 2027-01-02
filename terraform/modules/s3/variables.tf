variable "bucket_name" {
  description = "Globally unique bucket name."
  type        = string
}

variable "expiration_days" {
  description = "Delete current objects after this many days. null keeps them."
  type        = number
  default     = null
}

variable "noncurrent_expiration_days" {
  description = "Delete old object versions after this many days."
  type        = number
  default     = 90
}

variable "policy_statements" {
  description = "Extra bucket policy statements, added to the TLS-only rule."
  type        = any
  default     = []
}
