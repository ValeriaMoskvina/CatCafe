ifneq ($(wildcard .env),)
    include .env
    export
endif

.PHONY: build start stop remove restart build-start clean-start infra-up infra-down observability-up observability-down logs test server-build server-run server-stop server-rm frontend-build frontend-run frontend-stop frontend-rm cats-worker-build cats-worker-run cats-worker-stop cats-worker-rm cats-brain-build cats-brain-run cats-brain-stop cats-brain-rm docker-compose-build docker-compose-up docker-compose-down docker-compose-rm k8s-build k8s-up k8s-down k8s-status

build: docker-compose-build

start: docker-compose-up

stop: docker-compose-down

remove: docker-compose-rm

restart: docker-compose-down docker-compose-up

build-start: docker-compose-build docker-compose-up

clean-start: infra-up docker-compose-build docker-compose-up

infra-up:
	docker compose --env-file .env -f deployments/docker-compose.yml up -d rabbitmq postgres

infra-down:
	docker compose --env-file .env -f deployments/docker-compose.yml stop rabbitmq postgres

observability-up:
	docker compose --env-file .env -f deployments/docker-compose.yml up -d jaeger otel-collector prometheus elasticsearch kibana postgres-exporter grafana

observability-down:
	docker compose --env-file .env -f deployments/docker-compose.yml stop jaeger otel-collector prometheus elasticsearch kibana postgres-exporter grafana

logs:
	docker compose --env-file .env -f deployments/docker-compose.yml logs -f

test:
	dotnet test CatCafe.sln

server-build:
	docker build -t server -f apps/server/Dockerfile .

server-run:
	docker run --network catcafe-net --env-file .env -p $(or $(SERVER_PORT),8080):80 server

server-stop:
	docker stop $$(docker ps -q --filter ancestor=server)

server-rm:
	docker rm $$(docker ps -a -q --filter ancestor=server)

frontend-build:
	docker build --build-arg VITE_MAX_CATS_PER_USER=$(or $(CATS_MAX_ALLOWED_PER_USER),3) -t frontend -f apps/frontend/Dockerfile .

frontend-run:
	docker run --network catcafe-net --env-file .env -p $(or $(FRONTEND_PORT),3000):80 frontend

frontend-stop:
	docker stop $$(docker ps -q --filter ancestor=frontend)

frontend-rm:
	docker rm $$(docker ps -a -q --filter ancestor=frontend)

cats-worker-build:
	docker build -t cats-worker -f apps/cats-worker/Dockerfile .

cats-worker-run:
	docker run --network catcafe-net --env-file .env -e ServerApi__BaseUrl=http://server cats-worker

cats-worker-stop:
	docker stop $$(docker ps -q --filter ancestor=cats-worker)

cats-worker-rm:
	docker rm $$(docker ps -a -q --filter ancestor=cats-worker)

cats-brain-build:
	docker build -t cats-brain -f apps/cats-brain/Dockerfile .

cats-brain-run:
	docker run --network catcafe-net --env-file .env -e ServerApi__BaseUrl=http://server cats-brain

cats-brain-stop:
	docker stop $$(docker ps -q --filter ancestor=cats-brain)

cats-brain-rm:
	docker rm $$(docker ps -a -q --filter ancestor=cats-brain)

docker-compose-build:
	docker compose --env-file .env -f deployments/docker-compose.yml build

docker-compose-up:
	docker compose --env-file .env -f deployments/docker-compose.yml up -d

docker-compose-down:
	docker compose --env-file .env -f deployments/docker-compose.yml down

docker-compose-rm:
	docker compose --env-file .env -f deployments/docker-compose.yml rm

k8s-build:
	docker build -t catcafe-server:latest -f apps/server/Dockerfile .
	docker build -t catcafe-cats-brain:latest -f apps/cats-brain/Dockerfile .
	docker build -t catcafe-cats-worker:latest -f apps/cats-worker/Dockerfile .
	docker build --build-arg VITE_MAX_CATS_PER_USER=$(or $(CATS_MAX_ALLOWED_PER_USER),3) -t catcafe-frontend:latest -f apps/frontend/Dockerfile .

k8s-up:
	bash deployments/k8s/prepare-manifests.sh
	kubectl apply -k deployments/k8s/.rendered

k8s-down:
	@if [ -d deployments/k8s/.rendered ]; then kubectl delete -k deployments/k8s/.rendered --ignore-not-found; else kubectl delete -k deployments/k8s --ignore-not-found; fi

k8s-status:
	kubectl -n catcafe get pods,svc,ingress,pvc
