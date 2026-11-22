#!/usr/bin/env bash
# Deploys a container image to the Render web service and waits until the new version answers.
#   tools/ci/render-deploy.sh <image reference> <expected version>
# Environment: RENDER_DEPLOY_HOOK_URL (deploy hook of the service, secret), PRODUCTION_URL,
# DEPLOY_TIMEOUT_SECONDS (optional, default 900).
set -euo pipefail

image="${1:?image reference required}"
version="${2:?expected version required}"
: "${RENDER_DEPLOY_HOOK_URL:?RENDER_DEPLOY_HOOK_URL is not set}"
: "${PRODUCTION_URL:?PRODUCTION_URL is not set}"
timeout="${DEPLOY_TIMEOUT_SECONDS:-900}"
health_url="${PRODUCTION_URL%/}/health/ready"

if [[ "$RENDER_DEPLOY_HOOK_URL" != *\?* ]]; then
  echo "::error::RENDER_DEPLOY_HOOK_URL must be the full deploy hook URL including its key parameter."
  exit 1
fi

encoded_image="$(jq -rn --arg value "$image" '$value | @uri')"
echo "Requesting the deployment of $image"
status="$(curl --silent --show-error --output /dev/null --write-out '%{http_code}' \
  --request POST "${RENDER_DEPLOY_HOOK_URL}&imgURL=${encoded_image}")"
if [[ "$status" != "200" && "$status" != "201" && "$status" != "202" ]]; then
  echo "::error::Render rejected the deployment request with HTTP $status."
  exit 1
fi

echo "Waiting up to ${timeout}s for version $version at $health_url"
deadline=$((SECONDS + timeout))
while ((SECONDS < deadline)); do
  body="$(curl --silent --max-time 30 "$health_url" || true)"
  live_version="$(jq -r '.version // empty' <<<"$body" 2>/dev/null || true)"
  live_status="$(jq -r '.status // empty' <<<"$body" 2>/dev/null || true)"
  if [[ "$live_version" == "$version" && "$live_status" == "Healthy" ]]; then
    echo "Version $version is live and healthy."
    exit 0
  fi
  echo "Live version: ${live_version:-none}, status: ${live_status:-unreachable}; checking again in 20s"
  sleep 20
done

echo "::error::Version $version did not become healthy within ${timeout}s. Render keeps the previous version running when the new one fails its health check."
exit 1
