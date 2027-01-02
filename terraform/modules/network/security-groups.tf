resource "aws_security_group" "nyx" {
  name        = "${var.name_prefix}-nyx"
  description = "Public server: web and k3s server"
  vpc_id      = aws_vpc.this.id

  tags = { Name = "${var.name_prefix}-nyx" }
}

resource "aws_security_group" "erebus" {
  name        = "${var.name_prefix}-erebus"
  description = "Database server: reachable only from nyx"
  vpc_id      = aws_vpc.this.id

  tags = { Name = "${var.name_prefix}-erebus" }
}

locals {
  # Traffic between the two servers.
  nyx_from_erebus = {
    k3s_api = { protocol = "tcp", port = 6443 }
    flannel = { protocol = "udp", port = 8472 }
    kubelet = { protocol = "tcp", port = 10250 }
  }
  erebus_from_nyx = {
    postgres = { protocol = "tcp", port = var.postgres_node_port }
    flannel  = { protocol = "udp", port = 8472 }
    kubelet  = { protocol = "tcp", port = 10250 }
  }
}

# Open to the internet.
resource "aws_vpc_security_group_ingress_rule" "nyx_web" {
  for_each = { http = 80, https = 443 }

  security_group_id = aws_security_group.nyx.id
  description       = each.key
  cidr_ipv4         = "0.0.0.0/0"
  ip_protocol       = "tcp"
  from_port         = each.value
  to_port           = each.value
}

resource "aws_vpc_security_group_ingress_rule" "nyx_from_erebus" {
  for_each = local.nyx_from_erebus

  security_group_id            = aws_security_group.nyx.id
  referenced_security_group_id = aws_security_group.erebus.id
  description                  = each.key
  ip_protocol                  = each.value.protocol
  from_port                    = each.value.port
  to_port                      = each.value.port
}

resource "aws_vpc_security_group_ingress_rule" "erebus_from_nyx" {
  for_each = local.erebus_from_nyx

  security_group_id            = aws_security_group.erebus.id
  referenced_security_group_id = aws_security_group.nyx.id
  description                  = each.key
  ip_protocol                  = each.value.protocol
  from_port                    = each.value.port
  to_port                      = each.value.port
}

# Outbound is open: both servers pull packages and images without a NAT gateway.
resource "aws_vpc_security_group_egress_rule" "all" {
  for_each = {
    nyx    = aws_security_group.nyx.id
    erebus = aws_security_group.erebus.id
  }

  security_group_id = each.value
  cidr_ipv4         = "0.0.0.0/0"
  ip_protocol       = "-1"
}
