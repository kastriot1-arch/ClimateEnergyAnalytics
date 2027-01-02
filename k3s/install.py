#!/usr/bin/env python3
"""Install k3s on nyx (server) and erebus (agent) over SSH through SSM.

Needs: aws login, the Session Manager plugin, and the SSH key loaded in ssh-agent.
Run in this order: check, server, token, agent, verify.
"""
import argparse
import base64
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
REGION = "eu-central-1"

K3S_VERSION = "v1.37.4+k3s1"
INSTALL_URL = "https://raw.githubusercontent.com/k3s-io/k3s/v1.37.4%2Bk3s1/install.sh"
INSTALL_SHA256 = "ed01f89fd977bf20ac1516bbebf8370bf3ddbaa55dac8aba610956a4c78cc00b"

PROVIDER_URL = ("https://artifacts.k8s.io/binaries/cloud-provider-aws/v1.37.1/"
                "linux/amd64/ecr-credential-provider-linux-amd64")
PROVIDER_SHA256 = "f05b9d72cfd73782e75943d746172cbad5bc89a0e42b0cd98b784565f1bfe33e"
PROVIDER_DIR = "/var/lib/rancher/credentialprovider"

TOKEN_SOURCE = "/var/lib/rancher/k3s/server/node-token"
TOKEN_TARGET = "/etc/rancher/k3s/token"


def aws(*args):
    return subprocess.run(["aws", *args, "--region", REGION, "--output", "text"],
                          check=True, capture_output=True, text=True).stdout.strip()


def ssh_command(server, remote):
    instance = aws("ec2", "describe-instances",
                   "--filters", f"Name=tag:Name,Values=prod-{server}",
                   "Name=instance-state-name,Values=running",
                   "--query", "Reservations[].Instances[].InstanceId")
    if not instance.startswith("i-") or len(instance.split()) != 1:
        sys.exit(f"Expected one running server named prod-{server}.")
    proxy = (f"aws ssm start-session --region {REGION} --target %h "
             "--document-name AWS-StartSSHSession --parameters portNumber=%p")
    return ["ssh", "-o", "BatchMode=yes", "-o", "ConnectTimeout=30",
            "-o", f"ProxyCommand={proxy}", f"ubuntu@{instance}", remote]


def run(server, script):
    print(f"== {server}", flush=True)
    subprocess.run(ssh_command(server, "sudo bash -s"), check=True, text=True,
                   input="set -euo pipefail\n" + script)


def put(name, target):
    data = base64.b64encode((HERE / name).read_bytes()).decode()
    return f"echo {data} | base64 -d | install -D -m 600 /dev/stdin {target}\n"


def download(url, sha256, path):
    return (f"curl -fsSL --max-time 300 -o {path} '{url}'\n"
            f'echo "{sha256}  {path}" | sha256sum -c -\n')


def install(server, config, role):
    script = "tmp=$(mktemp -d)\ntrap 'rm -rf \"$tmp\"' EXIT\n"
    if role == "agent":
        script += f"test -s {TOKEN_TARGET} || {{ echo 'Run the token step first.'; exit 1; }}\n"
    script += download(PROVIDER_URL, PROVIDER_SHA256, "$tmp/provider")
    script += f"install -D -m 755 \"$tmp/provider\" {PROVIDER_DIR}/bin/ecr-credential-provider\n"
    script += put("credential-provider.yaml", f"{PROVIDER_DIR}/config.yaml")
    script += put(config, "/etc/rancher/k3s/config.yaml")
    script += download(INSTALL_URL, INSTALL_SHA256, "$tmp/install.sh")
    script += f"INSTALL_K3S_VERSION='{K3S_VERSION}' sh \"$tmp/install.sh\" {role}\n"
    run(server, script)


def check():
    for server in ("nyx", "erebus"):
        run(server, "command -v k3s >/dev/null && k3s --version || echo 'k3s: not installed'\n"
                    "free -m\ndf -h /\n")


def token():
    """Stream the join token from nyx to erebus without printing or saving it here."""
    source = subprocess.Popen(ssh_command("nyx", f"sudo cat {TOKEN_SOURCE}"),
                              stdout=subprocess.PIPE)
    target = subprocess.run(
        ssh_command("erebus", f"sudo install -D -m 600 /dev/stdin {TOKEN_TARGET}"),
        stdin=source.stdout)
    source.stdout.close()
    if source.wait() != 0 or target.returncode != 0:
        sys.exit("Copying the token failed.")
    run("erebus", f"test -s {TOKEN_TARGET} && echo 'Token in place.'\n")


VERIFY = r"""
k() { k3s kubectl "$@"; }
k wait --for=condition=Ready node/nyx node/erebus --timeout=180s
k get nodes -o wide
k -n kube-system rollout status deployment/traefik --timeout=300s
k3s secrets-encrypt status

ns=k3s-test
trap 'k delete namespace $ns --ignore-not-found --timeout=120s' EXIT
k create namespace $ns
toleration='[{key: climate.io/role, value: db, effect: NoSchedule}]'

# A page served from erebus and reached through Traefik on nyx, plus one ECR pull per node.
k -n $ns apply -f - <<YAML
apiVersion: apps/v1
kind: Deployment
metadata: {name: web}
spec:
  selector: {matchLabels: {app: web}}
  template:
    metadata: {labels: {app: web}}
    spec:
      nodeSelector: {kubernetes.io/hostname: erebus}
      tolerations: $toleration
      containers: [{name: web, image: "nginx:1.28-alpine"}]
---
apiVersion: v1
kind: Service
metadata: {name: web}
spec:
  selector: {app: web}
  ports: [{port: 80}]
---
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata: {name: web}
spec:
  rules:
    - host: k3s-test.internal
      http:
        paths:
          - {path: /, pathType: Prefix, backend: {service: {name: web, port: {number: 80}}}}
---
apiVersion: v1
kind: Pod
metadata: {name: ecr-nyx}
spec:
  nodeName: nyx
  containers: [{name: api, image: "$IMAGE", command: ["sleep", "300"]}]
---
apiVersion: v1
kind: Pod
metadata: {name: ecr-erebus}
spec:
  nodeName: erebus
  tolerations: $toleration
  containers: [{name: api, image: "$IMAGE", command: ["sleep", "300"]}]
YAML

k -n $ns rollout status deployment/web --timeout=240s
k -n $ns wait --for=condition=Ready pod/ecr-nyx pod/ecr-erebus --timeout=300s
k -n $ns get pods -o wide
curl -fsS --retry 12 --retry-delay 5 --retry-all-errors -H 'Host: k3s-test.internal' \
  -o /dev/null -w 'test page through Traefik: HTTP %{http_code}\n' http://127.0.0.1/
"""


def verify(tag):
    account = aws("sts", "get-caller-identity", "--query", "Account")
    image = f"{account}.dkr.ecr.{REGION}.amazonaws.com/climate/api:{tag}"
    run("nyx", f"IMAGE='{image}'\n" + VERIFY)


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("step", choices=["check", "server", "token", "agent", "verify"])
    parser.add_argument("--tag", help="climate/api image tag for verify (a commit SHA)")
    args = parser.parse_args()
    if args.step == "verify" and not args.tag:
        parser.error("verify needs --tag")
    steps = {
        "check": check,
        "server": lambda: install("nyx", "server.yaml", "server"),
        "token": token,
        "agent": lambda: install("erebus", "agent.yaml", "agent"),
        "verify": lambda: verify(args.tag),
    }
    steps[args.step]()


if __name__ == "__main__":
    main()
