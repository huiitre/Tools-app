# --- Build stage -------------------------------------------------
FROM node:20 AS build

WORKDIR /app

ARG VITE_MODE=production

ARG VITE_TOOLS_API_BASE_URL
ARG VITE_GOOGLE_CLIENT_ID_WEB
ARG VITE_GOOGLE_API_KEY
# Version affichée par le site, fournie par la CI (tags de release).
ARG APP_VERSION

ENV VITE_GOOGLE_CLIENT_ID_WEB=${VITE_GOOGLE_CLIENT_ID_WEB}
ENV VITE_GOOGLE_API_KEY=${VITE_GOOGLE_API_KEY}
ENV APP_VERSION=${APP_VERSION}

COPY package*.json ./
RUN npm ci

COPY . .
RUN npm run build -- --mode ${VITE_MODE}

# --- Runtime stage ------------------------------------------------
FROM nginx:alpine

RUN rm -rf /usr/share/nginx/html/*

COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
