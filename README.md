# NeoEyes NE301 → Local Azurite Pipeline

Cost-efficient local storage for NeoEyes NE301 edge AI camera. Uses Azurite instead of Azure cloud storage.

## Architecture

```
NeoEyes NE301  --[HTTP POST]-->  Upload API  -->  Azurite Blob  --[trigger]-->  Azure Function
                    :3000/upload                   (neoeyes)          (ProcessEventImage)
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

## Services

| Service   | Port | Description                        |
|-----------|------|------------------------------------|
| Azurite   | 10000–10002 | Blob, Queue, Table storage emulator |
| Upload API | 3000 | HTTP endpoint for NE301 image uploads |
| Functions | 7071 | Blob-triggered function (ProcessEventImage) |

## Azure Function: ProcessEventImage

Triggered when an image is uploaded to the `neoeyes` blob container. Add your processing logic (AI inference, notifications, etc.) in `NeoEyesFunctions/ProcessEventImage.cs`.

**Local debugging (without Docker):**

1. Copy `NeoEyesFunctions/local.settings.example.json` to `NeoEyesFunctions/local.settings.json`
2. Start Azurite (blob + queue + table): `docker compose up azurite -d`
3. Create the `neoeyes` container (blob triggers require it to exist). Either:
   - **Azure CLI:** `az storage container create -n neoeyes --connection-string "DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;BlobEndpoint=http://127.0.0.1:10000/devstoreaccount1;QueueEndpoint=http://127.0.0.1:10001/devstoreaccount1;TableEndpoint=http://127.0.0.1:10002/devstoreaccount1;"`
   - **Or** run `docker compose up -d` (start upload API) and do one test upload to `http://localhost:3000/upload`; the upload API creates the container.
4. Run the function: `cd NeoEyesFunctions && func start`
5. Or debug from Visual Studio / VS Code with the Azure Functions extension

**Troubleshooting "0 functions loaded":**

- **Azurite not running:** Start with `docker compose up azurite -d`. Blob triggers need blob + queue + table.
- **Container missing:** Create with `az storage container create -n neoeyes --connection-string "..."` or do one test upload.
- **Core Tools version:** Some 4.0.5xxx builds have issues with isolated worker metadata. Try upgrading: `npm i -g azure-functions-core-tools@4 --unsafe-perm true`.

If local `func start` still fails, use Docker for local dev: `docker compose up` runs upload + functions against Azurite.

`AzureWebJobsStorage` in local.settings.json points to Azurite at `127.0.0.1` when running on your host.

## Accepted upload formats

- **JSON** with base64 `image` field
- **Multipart form** with `image`, `file`, or `photo` field
- **Raw binary** (Content-Type: image/jpeg, etc.)

## Connection string (for apps on this machine)

```
DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;BlobEndpoint=http://127.0.0.1:10000/devstoreaccount1;QueueEndpoint=http://127.0.0.1:10001/devstoreaccount1;TableEndpoint=http://127.0.0.1:10002/devstoreaccount1;
```
