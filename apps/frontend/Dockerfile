FROM node:20-alpine AS build
WORKDIR /app

COPY apps/frontend/package.json apps/frontend/package-lock.json ./
RUN npm ci

COPY apps/frontend/ ./
ARG VITE_MAX_CATS_PER_USER=10
ENV VITE_MAX_CATS_PER_USER=$VITE_MAX_CATS_PER_USER
RUN npm run build

FROM nginx:alpine AS runtime
WORKDIR /usr/share/nginx/html
COPY --from=build /app/dist .
COPY apps/frontend/nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80

ENTRYPOINT ["nginx", "-g", "daemon off;"]
