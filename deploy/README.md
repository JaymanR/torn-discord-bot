# Deployment

A push to `main` runs the tests and publishes `ghcr.io/jaymanr/torn-discord-bot`. The server checks for a
new image every 5 minutes and restarts the bot when there is one. The server opens no ports and GitHub has
no access to it.

## First-time setup

### 1. Publish the image

Merge to `main` and wait for the `ci` workflow to pass. Then open the package from the repository page and,
under **Package settings**, change its visibility to **Public**. Packages start out private, and the server
pulls without signing in.

### 2. Create the container

On the Proxmox host, create a **Debian** Docker LXC with the
[community helper script](https://github.com/community-scripts/ProxmoxVE/blob/main/ct/docker.sh). It runs as
root on the host, so read it first. 8 GB of disk is plenty.

The remaining steps run **inside the container**, as root.

### 3. Copy the files

```bash
mkdir -p /opt/torndiscordbot/secrets
cd /opt/torndiscordbot
source=https://raw.githubusercontent.com/JaymanR/torn-discord-bot/main/deploy
curl -fsSL "$source/compose.yaml" -o compose.yaml
curl -fsSL "$source/torndiscordbot-update.service" -o /etc/systemd/system/torndiscordbot-update.service
curl -fsSL "$source/torndiscordbot-update.timer" -o /etc/systemd/system/torndiscordbot-update.timer
```

### 4. Add the secrets

Use a Discord bot token that development doesn't use, or both bots will answer the same commands.

```bash
read -rsp "Discord bot token: " token && printf '%s' "$token" > secrets/discord_token; unset token; echo
```

Create a master key. This keeps an existing one, because replacing it makes saved API keys unreadable. If you
are moving an existing database to this server, copy its master key here instead.

```bash
[ -f secrets/master_key ] || openssl rand -base64 32 > secrets/master_key
```

The bot runs as UID 1654, which must be able to read both files:

```bash
chown 1654:1654 secrets/discord_token secrets/master_key
chmod 400 secrets/discord_token secrets/master_key
```

Save a copy of the master key somewhere off the server, such as a password manager.

### 5. Start the bot

```bash
systemctl daemon-reload
systemctl start torndiscordbot-update.service
docker compose logs --follow
```

Once the logs look right, press Ctrl+C and turn on automatic updates:

```bash
systemctl enable --now torndiscordbot-update.timer
```

## Day to day

Run these in `/opt/torndiscordbot`.

| Task | Command |
|---|---|
| See the bot's logs | `docker compose logs --tail 100` |
| See whether it is running | `docker compose ps` |
| See recent update runs | `journalctl -u torndiscordbot-update.service -n 50` |
| Update now | `systemctl start torndiscordbot-update.service` |
| Stop automatic updates | `systemctl disable --now torndiscordbot-update.timer` |

A failed workflow publishes nothing, so the server stays on the last good image. A build that passes its tests
but crashes on the server is not rolled back automatically.

Only the image updates itself. After changing a file in this folder, copy it to the server again (step 3), then
run `systemctl daemon-reload`.

## Rolling back

Every build is also tagged `sha-<short commit hash>`; the package page lists them. To stay on one:

```bash
echo "BOT_TAG=sha-1a2b3c4" > .env
systemctl start torndiscordbot-update.service
```

Delete `.env` and run the update again to return to the newest build.

Database migrations run when the bot starts, and going back to an older image doesn't undo them. If the newer
build changed the database, restore a backup too.

## Backups

The database is in a Docker volume and the secrets are in `/opt/torndiscordbot/secrets`, so a Proxmox backup of
the container covers both. Schedule one, and take one before deploying a change to the database. Those backups
hold the master key next to the data it protects, so store them somewhere private.
