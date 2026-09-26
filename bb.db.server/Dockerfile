FROM docker.io/library/mongo:7

ENV MONGO_INITDB_DATABASE=bbapi

COPY ["bb.db.server/init-mongo.js", "/docker-entrypoint-initdb.d/init-mongo.js"]

EXPOSE 27017
