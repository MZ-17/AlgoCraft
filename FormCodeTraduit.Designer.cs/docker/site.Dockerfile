# Site web d'AlgoCraft (pages statiques servies par nginx)
FROM nginx:alpine
COPY docker/nginx.conf /etc/nginx/conf.d/default.conf
COPY site-web/ /usr/share/nginx/html/
EXPOSE 80
