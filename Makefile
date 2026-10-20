ifneq ($(wildcard .env),)
    include .env
    export
#     export TF_VAR_aws_access_key ?= $(MINIO_ROOT_USER)
#     export TF_VAR_aws_secret_key ?= $(MINIO_ROOT_PASSWORD)
endif

.PHONY: build start stop remove restart build-start clean-start infra-up init-local tf-up tf-up-prod tf-init tf-plan tf-apply tf-destroy tf-plan-prod tf-apply-prod tf-fmt

# ==============================================================================
# Daily Development Workflow
# ==============================================================================

build: docker-compose-build

start: docker-compose-up

stop: docker-compose-down

remove: docker-compose-rm

restart: docker-compose-down docker-compose-up

build-start: docker-compose-build docker-compose-up

# ==============================================================================
# Clean Setup (First-time / Clean Run)
# ==============================================================================

# Complete clean run: start S3/Broker/DB -> init S3 bucket via Terraform -> build images -> start services
clean-start: init-local docker-compose-build docker-compose-up

# Prepare local infrastructure: start S3/Broker/DB and create S3 bucket via Terraform
init-local: infra-up tf-up

# Start only base infrastructure (MinIO, RabbitMQ, PostgreSQL) in background without workers
infra-up:
	docker-compose --env-file .env -f deployments/docker-compose.yml up -d minio rabbitmq postgres

# ==========================================
# Server Docker
# ==========================================

server-build:
	docker build -t server .

server-run:
	docker run -p $(SERVER_PORT):8080 server

server-stop:
	docker stop $(docker ps -q --filter ancestor=server)

server-rm:
	docker rm $(docker ps -a -q --filter ancestor=server)

# ==========================================
# Frontend Docker
# ==========================================

frontend-build:
	docker build -t frontend .

frontend-run:
	docker run -p $(FRONTEND_PORT):3000 frontend

frontend-stop:
	docker stop $(docker ps -q --filter ancestor=frontend)

frontend-rm:
	docker rm $(docker ps -a -q --filter ancestor=frontend)

# ==========================================
# Cats Worker Docker
# ==========================================

cats-worker-build:
	docker build -t cats-worker .

cats-worker-run:
	docker run cats-worker

cats-worker-stop:
	docker stop $(docker ps -q --filter ancestor=cats-worker)

cats-worker-rm:
	docker rm $(docker ps -a -q --filter ancestor=cats-worker)

# ==========================================
# Cats Brain Docker
# ==========================================

cats-brain-build:
	docker build -t cats-brain .

cats-brain-run:
	docker run cats-brain

cats-brain-stop:
	docker stop $(docker ps -q --filter ancestor=cats-brain)

cats-brain-rm:
	docker rm $(docker ps -a -q --filter ancestor=cats-brain)

# ==========================================
# Docker Compose
# ==========================================

docker-compose-build:
	docker-compose --env-file .env -f deployments/docker-compose.yml build

docker-compose-up:
	docker-compose --env-file .env -f deployments/docker-compose.yml up -d

docker-compose-down:
	docker-compose --env-file .env -f deployments/docker-compose.yml down

docker-compose-rm:
	docker-compose --env-file .env -f deployments/docker-compose.yml rm

# ==========================================
# Protobuf
# ==========================================

# Lint .proto files using buf
proto-lint:
	buf lint proto

# Generate gRPC/Protobuf code for server, LLM, and TTS workers
proto-gen:
	buf generate proto --template proto/buf.gen.server.yaml
	buf generate proto --path proto/llm --template proto/buf.gen.llm.yaml
	buf generate proto --path proto/tts --template proto/buf.gen.tts.yaml

# ==========================================
# Terraform & S3 Storage
# ==========================================

# Initialize and apply Terraform S3 configuration in one step
tf-up: tf-init tf-apply

# Initialize and apply Terraform S3 configuration on production MinIO
tf-up-prod: tf-init tf-apply-prod

# Download and initialize Terraform providers (run once initially)
tf-init:
	terraform -chdir=deployments/terraform init

# Preview changes to S3 bucket configuration on local MinIO
tf-plan:
	terraform -chdir=deployments/terraform plan

# Apply S3 configuration: create and configure goodnightapp-storage bucket in MinIO
tf-apply:
	terraform -chdir=deployments/terraform apply -auto-approve

# Destroy Terraform-managed resources (caution: deletes bucket)
tf-destroy:
	terraform -chdir=deployments/terraform destroy

# Preview S3 bucket configuration for production MinIO
tf-plan-prod:
	terraform -chdir=deployments/terraform plan -var="environment=production"

# Apply S3 bucket configuration to production MinIO server
tf-apply-prod:
	terraform -chdir=deployments/terraform apply -auto-approve -var="environment=production"

# Auto-format all .tf files in deployments/terraform to HashiCorp standard
tf-fmt:
	terraform -chdir=deployments/terraform fmt
