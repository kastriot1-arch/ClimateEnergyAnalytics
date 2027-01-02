# The bucket name is passed at init so the account ID stays out of Git:
#   terraform init -backend-config="bucket=<state_bucket_name from bootstrap>"
terraform {
  backend "s3" {
    key          = "prod/03-compute/terraform.tfstate"
    region       = "eu-central-1"
    encrypt      = true
    use_lockfile = true
  }
}
