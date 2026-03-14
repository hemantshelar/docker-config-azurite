# NeoEyes NE301 → Local Azurite Pipeline

Cost-efficient local storage for NeoEyes NE301 edge AI camera. Uses Azurite instead of Azure cloud storage.

## Architecture

```
NeoEyes NE301  --[HTTP POST]-->  .NET 8 API  -->  Azurite Blob
                    :3000/upload                   (local)
```

## Quick start

```bash
docker compose up -d
```

## NE301 configuration

In the NE301 web UI, set the **HTTP upload URL** to:

```
http://<your-PC-IP>:3000/upload
```

Example: `http://192.168.1.100:3000/upload`

Optionally set **X-Device-ID** (or **X-NeoEyes-ID**) header to identify the device in blob paths.

## Accepted formats

- **JSON** with base64 `image` field
- **Multipart form** with `image`, `file`, or `photo` field
- **Raw binary** (Content-Type: image/jpeg, etc.)

## Connection string (for apps on this machine)

```
DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;BlobEndpoint=http://127.0.0.1:10000/devstoreaccount1;QueueEndpoint=http://127.0.0.1:10001/devstoreaccount1;TableEndpoint=http://127.0.0.1:10002/devstoreaccount1;
```
