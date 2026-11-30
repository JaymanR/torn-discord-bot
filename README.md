# Torn Discord Bot

A Discord bot for [Torn](https://www.torn.com), a text-based online role-playing game. It sends players a direct
message when in-game cooldown timers end, when their energy or nerve is full, or when their company addiction
reaches a limit they set. Link your Torn API key, pick your reminders, and the bot does the checking.

**[Website and step-by-step tutorials](https://jaymanr.github.io/torn-discord-bot/)**

## Getting started

1. [Create a key for this bot](https://www.torn.com/preferences.php#tab=api?step=addNewKey&user=bars,cooldowns&title=Torn%20Discord%20Bot&company=employees&sensitiveData=1),
   which asks for your cooldowns, bars and company employees, with sensitive data included. A Limited Access key
   works too.
2. Run `/register` and paste the key into the form that opens. The form has the same link.
3. Run `/reminders`, tick the reminders you want and submit the form.

The bot has to share a server with you, and that server's privacy settings must allow direct messages from server
members.

## Commands

| Command | What it does |
|---|---|
| `/register` | Links your Torn API key. Run it again to replace the key. |
| `/reminders` | Opens a form to turn reminders on or off. You need to register first. |
| `/verify-key` | Checks your saved key and, if it works, resumes your reminders. |
| `/settings` | Shows your settings, where you can change [snooze](#snooze), [quiet hours](#quiet-hours) and the [addiction threshold](#company-addiction). You need to register first. |
| `/forget` | Deletes your stored API key and your reminder settings. |

The bot's replies to these commands are visible only to you.

## Reminders

| Reminder | When you get it | Buttons |
|---|---|---|
| Drug cooldown | When your drug cooldown ends | Items - Drugs |
| Booster cooldown | When your booster cooldown ends | Items |
| Energy full | When your energy bar is full | Gym |
| Nerve full | When your nerve bar is full | Crimes, Jail |
| Company addiction | When your company addiction reaches your threshold. Notifies daily while it stays above the threshold | Travel Agency |

You can turn on any combination. Each has its own messages and repeats, with buttons that open the matching
Torn page.

### How they work

- Reminders are off until you turn them on.
- When you turn a reminder on, the bot sends a direct message naming it, which also checks that it can reach you.
- A cooldown or bar reminder starts once the bot has seen something to wait for: a cooldown running, or a bar below
  full. Turning one on when there's nothing to wait for sends nothing until the next time.
- You get a message when the cooldown ends or the bar is full. If you don't start a new cooldown or spend from
  the bar, it's repeated: once, 15 minutes later, unless you change [snooze](#snooze).
- Starting a new cooldown of the same kind, or spending from the same bar, stops the repeats and begins the cycle
  again.
- Energy above 150 counts as stacking, so energy messages pause. Once your energy is 150 or less again, they start
  over from the first message as soon as your energy is full.

### Company addiction

The bot reads how much company effectiveness you lose to addiction, and messages you when that number reaches your
threshold. The threshold is 10 unless you press **Change threshold** in `/settings`, where you can pick any whole
number from 1 to 100.

- Torn records addiction once a day, between 18:00 and 18:15 TCT. The bot checks at 18:20 TCT, and messages you
  each day that you're at your threshold or above.
- Turning the alert on, or changing the threshold, also checks straight away, so you're told at once if you're
  already there. The 18:20 message still follows.
- Once your addiction drops below the threshold, the messages stop until a daily check finds it there again.
  [Snooze](#snooze) doesn't apply to this alert.
- Nothing is sent while you aren't in a company.
- The key needs your company's employee list with sensitive data, or Limited Access. Only your own entry is used.

### Snooze

Run `/settings` and press **Change snooze** to choose how reminders repeat. Your choice covers all your reminders
except [company addiction](#company-addiction).

| Setting | Choices | Default |
|---|---|---|
| Repeat a reminder | Never, once, 2, 3 or 5 times | Once |
| Time between repeats | 5, 15 or 30 minutes, 1 or 2 hours | 15 minutes |

A change also applies to reminders that are still repeating. One that has sent its last message doesn't start again
if you add repeats.

### Quiet hours

Quiet hours are times when the bot holds your reminders. They're off until you set them. Run `/settings`:

- **Set hours** gives the days you tick the same start and end time, and sets your time zone. Each day can have
  different hours, so run it again for the other days.
- **Clear hours** removes the hours of the days you tick.

Each quiet period belongs to the day it starts. Friday 23:00 to 07:00 runs into Saturday morning, and Saturday 01:00
to 09:00 starts early on Saturday. An end time that isn't later than the start is on the next day, so the same two
times mean 24 hours.

Times are on the hour. You can pick Torn time, which is the default, or one of the listed time zones, which follow
daylight saving.

A reminder that falls due during quiet hours is sent when they end, if it still applies, and any snooze repeats
follow from then. The warning about a rejected key waits too. Replies to your commands, and the message confirming
new reminders, arrive as usual.

### Timing

The bot checks for due reminders once a minute. While there's time left on a cooldown or until a bar is full, that
reminder isn't due again until the time is expected to run out. If something refills your energy or nerve early,
the reminder still waits for the original time. Otherwise a reminder is checked every 5 minutes, so a new cooldown
or spent energy or nerve can take that long to be noticed. Company addiction is checked once a day, at 18:20 TCT.

If something goes wrong, the bot tries again later:

| Problem | Next try |
|---|---|
| Torn can't be reached or returns an error | 5 minutes |
| Torn rejects your key, or the key lacks access | 30 minutes |
| The bot can't send you a direct message | 1 hour |

If Torn says your key is invalid or paused, the bot sends you one direct message with buttons to check the key
again, create a new one or open your API key settings. It won't send another until your key has worked again or
you've registered a new one. The reply to `/reminders` also tells you, each time you submit the form with a reminder
ticked.

After unpausing a key, press **Check my key** or run `/verify-key` to resume your reminders straight away.

## Your API key

- The key is checked with Torn before it's saved.
- It's encrypted with AES-256-GCM before it's stored, and tied to your Discord account.
- It's sent to Torn in a request header and isn't written to the logs.
- `/forget` deletes it from the bot's database. You can also revoke it in your Torn API settings.

See the [Privacy Policy](https://jaymanr.github.io/torn-discord-bot/privacy.html) and
[Terms & Conditions](https://jaymanr.github.io/torn-discord-bot/terms.html).

## Running your own copy

The bot is written in C# on .NET 10, using [NetCord](https://netcord.dev) for Discord and SQLite for storage. It
needs two secrets:

| Secret | Configuration key | Secret file |
|---|---|---|
| Discord bot token | `Discord:Token` | `/run/secrets/discord_token` |
| 32-byte master key, base64 | `Security:MasterKey` | `/run/secrets/master_key` |

Generate a master key with `openssl rand -base64 32`, and keep it safe: saved API keys can't be read without it.

The database is `torndiscordbot.db` in the working directory unless `Database:Path` says otherwise. It's created
and updated when the bot starts.

### With the .NET SDK

Store the secrets with user secrets:

```bash
dotnet user-secrets set "Discord:Token" "<your bot token>" --project TornDiscordBot
```

```bash
dotnet user-secrets set "Security:MasterKey" "$(openssl rand -base64 32)" --project TornDiscordBot
```

User secrets are only loaded in the Development environment:

```bash
DOTNET_ENVIRONMENT=Development dotnet run --project TornDiscordBot
```

### With Docker

Put the secrets in `secrets/discord_token` and `secrets/master_key`, make sure UID 1654 can read them, then run:

```bash
docker compose up --build --detach
```

### Tests

```bash
dotnet test TornDiscordBot.slnx
```

### Deployment

Pushing to `main` runs the tests and publishes a container image. See the [deployment guide](deploy/README.md).

---

This is an independent project. It isn't affiliated with or endorsed by Torn or Discord.
