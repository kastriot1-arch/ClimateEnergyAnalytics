data "aws_partition" "current" {}

# One server with its own IAM role, encrypted disk and IMDSv2.
resource "aws_iam_role" "this" {
  name = "${var.name}-server"

  assume_role_policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Effect    = "Allow"
      Principal = { Service = "ec2.amazonaws.com" }
      Action    = "sts:AssumeRole"
    }]
  })
}

resource "aws_iam_role_policy" "this" {
  name   = "server"
  role   = aws_iam_role.this.id
  policy = var.policy_json
}

# Lets the SSM agent register, so shells and tunnels need no open port.
resource "aws_iam_role_policy_attachment" "ssm" {
  role       = aws_iam_role.this.name
  policy_arn = "arn:${data.aws_partition.current.partition}:iam::aws:policy/AmazonSSMManagedInstanceCore"
}

resource "aws_iam_instance_profile" "this" {
  name = "${var.name}-server"
  role = aws_iam_role.this.name
}

resource "aws_instance" "this" {
  ami                     = var.ami_id
  instance_type           = var.instance_type
  subnet_id               = var.subnet_id
  vpc_security_group_ids  = [var.security_group_id]
  key_name                = var.key_name
  iam_instance_profile    = aws_iam_instance_profile.this.name
  disable_api_termination = var.termination_protection

  # Needed for outbound access: there is no NAT gateway.
  associate_public_ip_address = true

  # Hop limit 1 keeps pods away from the server's role.
  metadata_options {
    http_endpoint               = "enabled"
    http_tokens                 = "required"
    http_put_response_hop_limit = 1
  }

  root_block_device {
    volume_type = "gp3"
    volume_size = var.volume_size_gb
    encrypted   = true
    tags        = { Name = var.name }
  }

  tags = { Name = var.name }

  lifecycle {
    # A newer AMI, or a stopped server losing its public IP, must not replace the server.
    ignore_changes = [ami, associate_public_ip_address]
  }
}

resource "aws_eip" "this" {
  count = var.elastic_ip ? 1 : 0

  domain   = "vpc"
  instance = aws_instance.this.id

  tags = { Name = var.name }
}
