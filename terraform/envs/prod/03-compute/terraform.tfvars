environment = "prod"

servers = {
  nyx = {
    instance_type          = "m7i-flex.large"
    volume_size_gb         = 30
    elastic_ip             = true
    termination_protection = false
    secrets                = ["postgres", "api", "ml", "keycloak"]
  }
  erebus = {
    instance_type          = "t3.small"
    volume_size_gb         = 20
    elastic_ip             = false
    termination_protection = true
    secrets                = ["postgres"]
  }
}

# Put your public key in local.auto.tfvars (git-ignored):
# ssh_public_key = "ssh-ed25519 AAAA... you@laptop"
