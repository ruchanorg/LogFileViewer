# App: LogFileViewer

Web viewer for the apps' daily log files, ASP.NET Core 8 MVC, no database. Follows the pattern in hosting-apps.md.

| Item | Value |
|---|---|
| Repo | https://github.com/ruchanorg/LogFileViewer, branch `master` |
| Deploys | on every push to `master`, workflow `.github/workflows/deploy.yml` ("Deploy to VPS"); also **Run workflow** by hand |
| Image | `ghcr.io/ruchanorg/logfileviewer` (lowercase; GHCR requires it) |
| Container | `logfileviewer`, `127.0.0.1:<HOST_PORT>` → 8080 inside, runs as UID 1654, `TZ=Asia/Kathmandu` |
| Config | `/srv/apps/LogFileViewer/config` → `/app/config`: `logfolders.json` and the login cookie keys (`keys/`), so logins survive redeploys |
| Logs it shows | `/srv/logs` → `/logs` (read-only). Every `/srv/logs/<app>/` folder is listed automatically; files are `log-yyyy-MM-dd.log` |
| Health | `curl http://127.0.0.1:<HOST_PORT>/health` → `ok` |
| Domain | `logs.ruchan.com.np` (proposed) |
| Settings | Repo **Settings → Secrets and variables → Actions**: variable `HOST_PORT`; secrets `ADMIN_USERNAME`, `ADMIN_PASSWORD`. The deploy stops with a clear error if any is missing. |

## Release steps

### On GitHub (you)

1. Repo **Settings → Secrets and variables → Actions**:
   - **Variables** tab: `HOST_PORT` = the next free port from the hosting-apps table (e.g. `5004`).
   - **Secrets** tab: `ADMIN_USERNAME` and `ADMIN_PASSWORD` (a long, unique password).
2. Check **Settings → Actions → Runners** shows the org runner `vps-ovh` is available to this repo (org runner groups can be limited to selected repos).

### At OVH (you)

3. DNS zone for ruchan.com.np: add an **A** record `logs` → `207.11.163.40`.

### On your PC (you, or Claude via Remote Control)

4. Point the local clone at the new repo (GitHub redirects the old URL, but this keeps it clean):

   ```powershell
   cd E:\LogFileViewer
   git remote set-url origin https://github.com/ruchanorg/LogFileViewer.git
   ```

5. Commit and push. The push starts the first deploy:

   ```powershell
   git add -A
   git commit -m "Docker deploy, central log root, file access fix"
   git push origin master
   ```

### On the VPS (before the first deploy finishes)

6. Folders:

   ```bash
   sudo mkdir -p /srv/apps/LogFileViewer/config /srv/logs
   sudo chown github-runner: /srv/apps/LogFileViewer
   sudo chown 1654:1654 /srv/apps/LogFileViewer/config
   ```

   Log files must be readable by UID 1654 (the default 644 file mode is enough).

7. nginx site `/etc/nginx/sites-available/LogFileViewer`:

   ```nginx
   server {
       listen 80;
       listen [::]:80;
       server_name logs.ruchan.com.np;
       access_log /var/log/nginx/LogFileViewer.access.log;
       error_log  /var/log/nginx/LogFileViewer.error.log;
       location / {
           proxy_pass http://127.0.0.1:<HOST_PORT>;
           proxy_http_version 1.1;
           proxy_set_header Host $host;
           proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
           proxy_set_header X-Forwarded-Proto $scheme;
           proxy_set_header X-Forwarded-Host $host;
       }
   }
   ```

   ```bash
   sudo ln -sfn /etc/nginx/sites-available/LogFileViewer /etc/nginx/sites-enabled/LogFileViewer
   sudo nginx -t && sudo systemctl reload nginx
   ```

8. Once `logs.ruchan.com.np` resolves: `sudo certbot --nginx -d logs.ruchan.com.np`.

9. Open https://logs.ruchan.com.np and sign in.

## What was tested (2026-12-17, in Docker)

- Refuses to start without `AdminCredentials__Username` / `__Password`; old admin/admin login gone.
- `/health` returns `ok`; login cookie still valid after the container was replaced.
- Requests for folders outside `/logs`, `../` paths and non-.log/.txt files are rejected.
- `log-yyyy-MM-dd.log` files sorted by the date in the name; Serilog `DBG`/`VRB`/`FTL` levels mapped correctly.
