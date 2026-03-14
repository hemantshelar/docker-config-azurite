#!/bin/bash
# Upload a file to NeoEyes upload API (stores in Azurite blob)
# Usage: ./upload-sample.sh [path-to-file]
# Example: ./upload-sample.sh ./sample.jpg

API_URL="${API_URL:-http://localhost:3000/upload}"
FILE="${1:-}"

if [ -z "$FILE" ] || [ ! -f "$FILE" ]; then
    echo "File not found: $FILE"
    echo "Usage: $0 <path-to-file>"
    exit 1
fi

echo "Uploading $FILE to $API_URL ..."

response=$(curl -s -X POST "$API_URL" \
    -H "X-Device-ID: script-test" \
    -F "file=@$FILE")

if echo "$response" | grep -q '"ok":true'; then
    blob=$(echo "$response" | grep -o '"blob":"[^"]*"' | cut -d'"' -f4)
    echo "Success! Blob: $blob"
else
    echo "Error: $response"
    exit 1
fi
