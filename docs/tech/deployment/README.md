# Docker, production, and AWS

## Local

Use Docker and Docker Compose for the API, database, and required services. Run Vite locally for fast frontend development or in a container. The repository includes compose.yaml and Dockerfiles under docker/.

Health checks and a database volume are in place. Configure services through environment variables. Commit `.env.example` and exclude secrets. Keep secrets out of frontend builds because browsers can read every value embedded in JavaScript.

## Proposed initial production setup

| Component | Deployment |
| --- | --- |
| React SPA | Build static files and serve them through hosting or a CDN with a fallback for SPA routes |
| ASP.NET Core API | Docker on one server with a reverse proxy and HTTPS |
| PostgreSQL | Prefer a separate managed service on a private network |
| Uploads | Object storage or persistent file storage outside the container |
| Worker | Initially run alongside the API if sufficient. Store job state in the database |

Compose suits an initial single-server setup. It provides no automatic fault tolerance across hosts, so server failure can cause downtime. Deployment requires a separate controlled SQL migrator for Database First, health checks, backups with tested restores, logs and alerts, and an application rollback plan compatible with the schema.

## Proposed AWS services for future deployment

| Component | Service |
| --- | --- |
| React | Private S3 and CloudFront with origin access and SPA routes configured |
| Docker image | ECR |
| API / worker | ECS on Fargate |
| HTTP/HTTPS and real-time connections | Application Load Balancer |
| PostgreSQL | RDS for PostgreSQL |
| Images, invoices, attachments | S3 with appropriate access controls |
| Secrets | Secrets Manager |
| Logs, metrics, alerts | CloudWatch |

This architecture is a proposal. No resources, region, or budget have been approved, and no AWS services have been provisioned. Kubernetes is unnecessary at this stage. Estimate costs based on actual instance counts, database, load balancer, networking, and storage needs.

## Preparing for migration

- Reuse Docker images and adjust deployment settings. Compose does not automatically convert to ECS tasks or services.
- Avoid storing files, sessions, or job state exclusively in container memory or on container disks.
- Separate the API and worker through configuration or separate processes as needed. Persist jobs and prevent duplicate processing.
- If real-time messaging is added later, plan message distribution and routing across SignalR replicas. ALB support for WebSockets alone cannot handle SignalR scale-out.
- Verify PostgreSQL versions, extensions, SQL migrations, and restores when moving to RDS. Docker does not migrate data automatically.
- Plan data copying, verification, cutover, and rollback. Avoid promising zero downtime before designing the migration.
- Gmail API and Google Pub/Sub remain on Google’s side. An AWS backend can receive webhooks and read Gmail once authentication, networking, and OAuth are configured.

## References

- [AWS containerized web architecture](https://docs.aws.amazon.com/solutions/building-a-containerized-and-scalable-web-application-on-aws/)
- [ECS Fargate](https://docs.aws.amazon.com/AmazonECS/latest/developerguide/AWS_Fargate.html)
- [Application Load Balancer listeners / WebSocket](https://docs.aws.amazon.com/elasticloadbalancing/latest/application/load-balancer-listeners.html)
