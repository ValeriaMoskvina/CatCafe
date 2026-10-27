ifneq ($(wildcard .env),)
    include .env
    export
endif

.PHONY: build start stop remove restart build-start clean-start infra-up init-local tf-up tf-up-prod tf-init tf-plan tf-apply tf-destroy tf-plan-prod tf-apply-prod tf-fmt

build: docker-compose-build

start: docker-compose-up

stop: docker-compose-down

remove: docker-compose-rm

restart: docker-compose-down docker-compose-up

build-start: docker-compose-build docker-compose-up

clean-start: init-local docker-compose-build docker-compose-up

init-local: infra-up tf-up

infra-up:
	docker-compose --env-file .env -f deployments/docker-compose.yml up -d minio rabbitmq postgres

server-build:
	docker build -t server -f apps/server/Dockerfile .

server-run:
	docker run -p $(SERVER_PORT):8080 server

server-stop:
	docker stop $$(docker ps -q --filter ancestor=server)

server-rm:
	docker rm $$(docker ps -a -q --filter ancestor=server)

frontend-build:
	docker build -t frontend -f apps/frontend/Dockerfile .

frontend-run:
	docker run -p $(FRONTEND_PORT):3000 frontend

frontend-stop:
	docker stop $$(docker ps -q --filter ancestor=frontend)

frontend-rm:
	docker rm $$(docker ps -a -q --filter ancestor=frontend)

cats-worker-build:
	docker build -t cats-worker -f apps/cats-worker/Dockerfile .

cats-worker-run:
	docker run cats-worker

cats-worker-stop:
	docker stop $$(docker ps -q --filter ancestor=cats-worker)

cats-worker-rm:
	docker rm $$(docker ps -a -q --filter ancestor=cats-worker)

cats-brain-build:
	docker build -t cats-brain -f apps/cats-brain/Dockerfile .

cats-brain-run:
	docker run cats-brain

cats-brain-stop:
	docker stop $$(docker ps -q --filter ancestor=cats-brain)

cats-brain-rm:
	docker rm $$(docker ps -a -q --filter ancestor=cats-brain)

docker-compose-build:
	docker-compose --env-file .env -f deployments/docker-compose.yml build

docker-compose-up:
	docker-compose --env-file .env -f deployments/docker-compose.yml up -d

docker-compose-down:
	docker-compose --env-file .env -f deployments/docker-compose.yml down

docker-compose-rm:
	docker-compose --env-file .env -f deployments/docker-compose.yml rm

proto-lint:
	buf lint proto

proto-gen:
	buf generate proto --template proto/buf.gen.server.yaml
	buf generate proto --path proto/llm --template proto/buf.gen.llm.yaml
	buf generate proto --path proto/tts --template proto/buf.gen.tts.yaml

tf-up: tf-init tf-apply

tf-up-prod: tf-init tf-apply-prod

tf-init:
	terraform -chdir=deployments/terraform init

tf-plan:
	terraform -chdir=deployments/terraform plan

tf-apply:
	terraform -chdir=deployments/terraform apply -auto-approve

tf-destroy:
	terraform -chdir=deployments/terraform destroy

tf-plan-prod:
	terraform -chdir=deployments/terraform plan -var="environment=production"

tf-apply-prod:
	terraform -chdir=deployments/terraform apply -auto-approve -var="environment=production"

tf-fmt:
	terraform -chdir=deployments/terraform fmt
