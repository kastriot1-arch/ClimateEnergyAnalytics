# Database tunnel with a fixed destination. Teammates get no shell and cannot pick another host.
resource "aws_ssm_document" "db_tunnel" {
  name            = "${var.project}-db-tunnel"
  document_type   = "Session"
  document_format = "JSON"

  content = jsonencode({
    schemaVersion = "1.0"
    description   = "Port forwarding to the project database"
    sessionType   = "Port"
    parameters = {
      localPortNumber = {
        type           = "String"
        default        = "5432"
        allowedPattern = "^[0-9]{1,5}$"
      }
    }
    properties = {
      type            = "LocalPortForwarding"
      host            = var.database_host
      portNumber      = tostring(var.database_port)
      localPortNumber = "{{ localPortNumber }}"
    }
  })
}

resource "aws_iam_role_policy" "developer_db_tunnel" {
  name = "db-tunnel"
  role = aws_iam_role.developer.id

  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [
      {
        Sid      = "TunnelThroughServer"
        Effect   = "Allow"
        Action   = "ssm:StartSession"
        Resource = "arn:${local.partition}:ec2:${data.aws_region.current.region}:${local.account_id}:instance/*"
        Condition = {
          StringEquals = { "ssm:resourceTag/Name" = var.tunnel_instance_name }
          # Without an allowed document there is no session, so no default shell.
          BoolIfExists = { "ssm:SessionDocumentAccessCheck" = "true" }
        }
      },
      {
        Sid      = "TunnelDocument"
        Effect   = "Allow"
        Action   = "ssm:StartSession"
        Resource = aws_ssm_document.db_tunnel.arn
      },
      {
        Sid       = "OwnSessions"
        Effect    = "Allow"
        Action    = ["ssm:TerminateSession", "ssm:ResumeSession"]
        Resource  = "arn:${local.partition}:ssm:*:${local.account_id}:session/*"
        Condition = { StringLike = { "ssm:resourceTag/aws:ssmmessages:session-id" = "$${aws:userid}" } }
      }
    ]
  })
}
