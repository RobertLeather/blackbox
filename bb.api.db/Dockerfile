FROM mongo:7

ENV MONGO_INITDB_DATABASE=bbapi

COPY init-mongo.js /docker-entrypoint-initdb.d/init-mongo.js

EXPOSE 27017
