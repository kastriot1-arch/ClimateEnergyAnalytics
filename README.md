# ClimateEnergyAnalytics

Climate and renewable energy analytics: weather and energy data is collected, passed through Kafka and stored in PostgreSQL. Built with .NET 10 (ASP.NET Core, EF Core).

## How the data flows

```text
Open-Meteo    ─┐
               ├─> API (ingestion) ─> Kafka ─> consumer (in the API) ─> PostgreSQL
Energy-Charts ─┘
```

- Ingestion is started by hand, with `POST /api/ingestion/weather/sync` and `POST /api/ingestion/energy/sync`.
- Topics are `weather.hourly` and `energy.generation`. Only the weather topic has a consumer so far.

Not in the repository yet: authentication, frontend, ML service, Spark, CRUD endpoints, Helm charts and tests.

## Repository layout

| Path | What is in it |
|---|---|
| `ClimateEnergy.Api/` | The API: controllers, entities, EF Core migrations, ingestion, Kafka producer and consumer |
| `Dockerfile` | Two images: `api` (default) and `migrations` |
| `compose.yaml` | The local environment |
| `.github/workflows/ci.yml` | CI |
| `terraform/` | AWS infrastructure |
| `k3s/` | Kubernetes cluster installation |

## Run it locally

You need Docker with Compose. The .NET SDK is not required, because the build runs in a container.

1. Copy `.env.example` to `.env` and set `POSTGRES_PASSWORD` (without `;`).
2. If ports 5432 or 8080 are taken, set `POSTGRES_HOST_PORT` and `API_HOST_PORT` in `.env`.
3. Start everything:

   ```bash
   docker compose up -d --build --wait
   ```

This starts PostgreSQL and Kafka, creates the topics, runs the migrations and starts the API. Swagger UI is at `http://localhost:8080/swagger`.

The API does not run migrations itself. After adding a migration, run the command above again.

`docker compose down` stops everything and keeps the data. Add `-v` to delete the data too.

## How we work

1. Create a `feature/...` branch from `master`.
2. Open a pull request into `master`.
3. Never commit passwords, keys, `.env` files or Terraform state.

## CI

| Job | Runs on | Does |
|---|---|---|
| `build-test` | every push and pull request | restore, build, test |
| `ecr-push` | `master` only | builds the `api` and `migrations` images and pushes them to ECR, tagged with the commit SHA |

There is no test project yet, so the test step passes without testing anything. CI does not deploy.

## Infrastructure

Only the infrastructure owner applies Terraform and installs the cluster.

### Terraform

| Path | What is in it |
|---|---|
| `bootstrap/` | The S3 bucket for Terraform state |
| `modules/` | Reusable parts |
| `stacks/00-shared` | ECR, IAM roles, CloudTrail |
| `stacks/01-network` | VPC, subnet, security groups |
| `stacks/02-data` | Backup and log buckets, empty secrets |
| `stacks/03-compute` | The two servers and private DNS |
| `envs/prod/` | The folder Terraform is run from, one per stack |

Apply the stacks in number order. The state bucket name is passed at `init` with `-backend-config="bucket=..."`. Secret values are set by hand in Secrets Manager.

### k3s

Two nodes: `nyx` runs the server and the applications, `erebus` is reserved for the database (label and taint `climate.io/role=db`). Servers are reached through AWS SSM; port 22 is closed.

`k3s/install.py` is run in this order:

```text
check -> server -> token -> agent -> verify --tag <commit SHA>
```

It needs `aws login`, the Session Manager plugin and the SSH key loaded in `ssh-agent`.

## TODO: AWS access for the team

Colleagues do not have AWS access yet. The roles `climate-developer` (view, start and stop the servers, database tunnel) and `climate-viewer` (view only) already exist.

- [ ] Create an IAM user for each colleague and turn on MFA.
- [ ] Allow each user to assume their role (`sts:AssumeRole`).
- [ ] Check that a sign-in with `aws login` passes the MFA condition.
- [ ] Set `require_mfa = true` in `terraform/envs/prod/00-shared/terraform.tfvars` and apply.
- [ ] Colleagues install the AWS CLI and the Session Manager plugin.
- [ ] After PostgreSQL is deployed: create a database user for each person and test the tunnel (SSM document `climate-db-tunnel`).
