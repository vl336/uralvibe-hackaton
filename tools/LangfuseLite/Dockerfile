FROM node:22-alpine
RUN npm install --global --omit=dev --no-audit --no-fund langfuse-lite@0.1.2 \
    && npm cache clean --force \
    && mkdir -p /data \
    && chown node:node /data
# В 0.1.2 skip() теряет длину префикса неизвестного поля schema_url из OTLP .NET.
# Используем штатное чтение length-delimited полей. При обновлении пакета перепроверить.
RUN file="$(npm root -g)/langfuse-lite/dist/cli.js" \
    && grep -Fq 'wireType===2)this.pos+=this.uint32()' "$file" \
    && sed -i 's/wireType===2)this\.pos+=this\.uint32()/wireType===2)this.bytes()/' "$file"
USER node
ENV DO_NOT_TRACK=1
ENTRYPOINT ["langfuse-lite", "serve", "--host", "0.0.0.0", "--port", "3000", "--db", "/data/lite.db"]
